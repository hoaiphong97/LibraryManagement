using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;

namespace LibraryManagement.Auth;

/// <summary>
/// Đăng nhập bằng một mật khẩu duy nhất, dùng khi app chạy trên internet.
///
/// - Mật khẩu lấy từ biến môi trường APP_PASSWORD (hoặc cấu hình "AppPassword").
/// - Không có mật khẩu  -> không bật đăng nhập (chạy local như cũ).
/// - RequirePassword=true mà thiếu mật khẩu -> app từ chối khởi động,
///   để không bao giờ vô tình mở công khai khi deploy.
/// </summary>
public static class PasswordLogin
{
    private const string LoginPage = "/login.html";
    private const string LoginApi = "/api/auth/login";
    private const string RateLimitPolicy = "login";

    private static readonly string[] PublicPaths = { LoginPage, LoginApi, "/favicon.ico" };

    /// <returns>true nếu đăng nhập được bật.</returns>
    public static bool AddPasswordLogin(this WebApplicationBuilder builder)
    {
        var password = GetPassword(builder.Configuration);

        if (string.IsNullOrEmpty(password))
        {
            if (builder.Configuration.GetValue<bool>("RequirePassword"))
            {
                throw new InvalidOperationException(
                    "RequirePassword=true nhưng chưa đặt APP_PASSWORD. " +
                    "Hãy đặt secret APP_PASSWORD rồi khởi động lại.");
            }
            return false;
        }

        // Khoá mã hoá cookie phải nằm trên ổ bền, nếu không mỗi lần app
        // khởi động lại là phải đăng nhập lại.
        var keysPath = builder.Configuration["DataProtectionKeysPath"];
        if (!string.IsNullOrEmpty(keysPath))
        {
            Directory.CreateDirectory(keysPath);
            builder.Services.AddDataProtection()
                .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
                .SetApplicationName("LibraryManagement");
        }

        builder.Services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "tusach_auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromDays(90);
                options.SlidingExpiration = true;
            });

        // Chặn dò mật khẩu: tối đa 10 lần thử mỗi 5 phút cho mỗi địa chỉ IP.
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RateLimitPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(5)
                    }));
        });

        return true;
    }

    /// <summary>
    /// Đặt trước UseStaticFiles để cả giao diện lẫn API đều cần đăng nhập.
    /// </summary>
    public static void UsePasswordLogin(this WebApplication app)
    {
        app.UseAuthentication();

        app.Use(async (context, next) =>
        {
            var path = context.Request.Path;
            var isPublic = PublicPaths.Any(p => path.Equals(p, StringComparison.OrdinalIgnoreCase));

            if (isPublic || context.User.Identity?.IsAuthenticated == true)
            {
                await next();
                return;
            }

            if (path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = "Chưa đăng nhập" });
                return;
            }

            context.Response.Redirect(LoginPage);
        });

        app.UseRateLimiter();
    }

    public static void MapPasswordLogin(this WebApplication app)
    {
        var expected = SHA256.HashData(Encoding.UTF8.GetBytes(GetPassword(app.Configuration)!));

        app.MapPost(LoginApi, async (LoginRequest request, HttpContext context) =>
        {
            var actual = SHA256.HashData(Encoding.UTF8.GetBytes(request.Password ?? string.Empty));

            if (!CryptographicOperations.FixedTimeEquals(actual, expected))
            {
                await Task.Delay(500);
                return Results.Json(new { error = "Sai mật khẩu" },
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var identity = new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Name, "owner") },
                CookieAuthenticationDefaults.AuthenticationScheme);

            await context.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = true });

            return Results.NoContent();
        }).RequireRateLimiting(RateLimitPolicy);

        app.MapPost("/api/auth/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        });
    }

    private static string? GetPassword(IConfiguration configuration) =>
        configuration["APP_PASSWORD"] ?? configuration["AppPassword"];

    private record LoginRequest(string? Password);
}
