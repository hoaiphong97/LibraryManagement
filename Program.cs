using LibraryManagement.Auth;
using LibraryManagement.Data;
using LibraryManagement.Middleware;
using LibraryManagement.Repositories.Implementations;
using LibraryManagement.Repositories.Interfaces;
using LibraryManagement.Services.Implementations;
using LibraryManagement.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddAutoMapper(cfg => { }, Assembly.GetExecutingAssembly());

// Add SQLite Database
// Dùng đường dẫn tuyệt đối cạnh file thực thi để không phụ thuộc thư mục làm việc
// (tránh lỗi "unable to open database file" khi mở app từ Finder/bản publish).
var dbPath = Path.Combine(AppContext.BaseDirectory, "books.db");
builder.Services.AddDbContext<BookDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? $"Data Source={dbPath}"));

// Register Repositories
builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ISeriesRepository, SeriesRepository>();
builder.Services.AddScoped<IPreOrderRepository, PreOrderRepository>();
builder.Services.AddScoped<IWishListRepository, WishListRepository>();

// Register Services
builder.Services.AddScoped<IBookService, BookService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<ISeriesService, SeriesService>();
builder.Services.AddScoped<IImportService, ImportService>();
builder.Services.AddScoped<IDatabaseRestoreService, DatabaseRestoreService>();
builder.Services.AddScoped<IPreOrderService, PreOrderService>();
builder.Services.AddScoped<IWishListService, WishListService>();
builder.Services.AddScoped<IStatsService, StatsService>();

// Enable CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Đăng nhập một mật khẩu: chỉ bật khi có APP_PASSWORD (xem Auth/PasswordLogin.cs)
var passwordLoginEnabled = builder.AddPasswordLogin();

var app = builder.Build();

// Configure middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Add custom exception handling middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseCors("AllowAll");
if (passwordLoginEnabled)
{
    // Phải đứng trước UseStaticFiles để giao diện và API đều cần đăng nhập
    app.UsePasswordLogin();
}
app.UseStaticFiles();
app.MapControllers();
if (passwordLoginEnabled)
{
    app.MapPasswordLogin();
}
app.MapFallbackToFile("index.html");
// Auto migrate database
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BookDbContext>();
    db.Database.Migrate();
}
//builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 10 * 1024 * 1024);
app.Run();