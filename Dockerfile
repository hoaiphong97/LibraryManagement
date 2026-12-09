# ── Build ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore trước để tận dụng cache của Docker
COPY LibraryManagement.csproj ./
RUN dotnet restore LibraryManagement.csproj

COPY . .
RUN dotnet publish LibraryManagement.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ── Runtime ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .

# - Lắng nghe cổng 8080 (khớp internal_port trong fly.toml)
# - Tin header X-Forwarded-* của proxy để nhận biết HTTPS và IP người dùng
# - RequirePassword: thiếu APP_PASSWORD thì app không khởi động
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    RequirePassword=true

EXPOSE 8080
ENTRYPOINT ["dotnet", "LibraryManagement.dll"]
