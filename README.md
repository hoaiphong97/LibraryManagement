Đây là thư viện để quản lý sách được lập trình cho người tôi yêu


## Deploy lên Fly.io

App chạy trên Fly.io bằng `Dockerfile` và `fly.toml` trong repo.

- Database SQLite và khoá cookie nằm trên volume `tusach_data`, mount tại `/data`.
- Đăng nhập bằng một mật khẩu: đặt secret `APP_PASSWORD` trên Fly. Thiếu secret này app sẽ không khởi động.
- Chạy local không đặt `APP_PASSWORD` thì không cần đăng nhập, như trước.
