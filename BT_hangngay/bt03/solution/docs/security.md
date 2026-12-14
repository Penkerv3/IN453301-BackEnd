# Phần 2 — Bảo mật

## 2.1 CORS

- Policy `EduHubWeb` chỉ cho origin `http://localhost:5173` (đọc từ `Cors:AllowedOrigins`), method `GET`, `POST`, `PATCH`, header `Content-Type`; cho JS đọc header `X-Cache`; nhớ preflight 10 phút.
- `UseCors` đặt trước `UseRateLimiter` nên preflight `OPTIONS` không bị tính vào hạn mức.

```text
$ curl -i -X OPTIONS http://localhost:5003/api/v1/courses/1/registrations \
    -H "Origin: http://localhost:5173" -H "Access-Control-Request-Method: POST" \
    -H "Access-Control-Request-Headers: content-type"
HTTP/1.1 204 No Content
Access-Control-Allow-Headers: Content-Type
Access-Control-Allow-Methods: GET,POST,PATCH
Access-Control-Allow-Origin: http://localhost:5173
Access-Control-Max-Age: 600

$ curl -i -X OPTIONS ... -H "Origin: http://evil.example" ...
HTTP/1.1 204 No Content          # không có Access-Control-Allow-Origin: trình duyệt chặn
```

CORS chỉ là luật của trình duyệt: `curl` và Postman vẫn gọi được API, nên CORS không thay cho xác thực.

## 2.2 Rate limiting

Fixed window `writes`: 5 lần ghi mỗi 60 giây (cấu hình `RateLimiting:PermitLimit`, `RateLimiting:WindowSeconds`), gắn vào `POST` và `PATCH` bằng `.RequireRateLimiting("writes")`. Lần thứ 6 trả:

```text
HTTP/1.1 429 Too Many Requests
Content-Type: application/problem+json
Retry-After: 53

{"type":"https://tools.ietf.org/html/rfc6585#section-4","title":"Too Many Requests","status":429,
 "detail":"Too many write requests. Please wait and try again."}
```

## 2.3 Secret và HTTPS

- `appsettings.json` không chứa mật khẩu. Khi phát triển:

  ```bash
  cd src/EduHub.MiniApi
  dotnet user-secrets set "ConnectionStrings:Default" \
    "Host=localhost;Port=5432;Database=eduhub_bt03;Username=postgres;Password=<mật khẩu trong .env>"
  ```

  Môi trường khác dùng biến `ConnectionStrings__Default`.
- `docker-compose.yml` đọc `POSTGRES_PASSWORD` từ `.env`; kho chỉ có `.env.example`, còn `.env` nằm trong `.gitignore`.
- Ngoài Development: `UseHsts()` và `UseHttpsRedirection()`.

## Vì sao truy vấn tham số chống được SQL injection?

Với `WHERE id = @id`, câu SQL và giá trị được gửi **tách riêng** tới PostgreSQL: câu lệnh được phân tích trước, giá trị chỉ được đưa vào chỗ `@id` như dữ liệu. Dù người dùng gõ `1 OR 1=1` hay `'; DROP TABLE ...`, chuỗi đó vẫn chỉ là một giá trị (hoặc bị từ chối vì sai kiểu), không bao giờ trở thành một phần câu lệnh. Ngược lại, nối chuỗi `$"... WHERE email = '{email}'"` để dữ liệu nhập vào đổi được cấu trúc câu SQL.
