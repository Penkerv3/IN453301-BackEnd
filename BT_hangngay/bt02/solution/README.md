# EduHub mini — Bài tập 02 (bản mẫu của giảng viên)

Môn **IN4533 — Lập trình Back End**. Bản giải mẫu cho [Bài tập 02](../../../02_Bai-tap/bai-tap-02-csdl-api.html): ba tệp SQL, tài liệu thiết kế API và một Minimal API (ASP.NET Core, .NET 10, Npgsql) kết nối PostgreSQL.

```
sql/01-schema.sql   sql/02-seed.sql   sql/03-queries.sql
docs/api.md         docs/requests.md
src/                Minimal API (EduHub.MiniApi)
docker-compose.yml  PostgreSQL 18 cho máy chưa cài sẵn
```

## Cách cài PostgreSQL

Chọn một trong ba cách (ghi cách em chọn vào README bài nộp):

1. **Docker** (khuyên dùng): `docker compose up -d` — tạo sẵn CSDL `eduhub_bt02`, người dùng `postgres`, mật khẩu `postgres`, cổng 5432.
2. **Cài trực tiếp** (postgresql.org hoặc `brew install postgresql@18`): tạo CSDL bằng `createdb eduhub_bt02`.
3. **Dịch vụ trực tuyến** (Neon, Supabase...): lấy connection string, đặt vào biến `ConnectionStrings__Default`.

## Nạp CSDL

```bash
# Docker:
docker compose exec -T postgres psql -U postgres -d eduhub_bt02 < sql/01-schema.sql
docker compose exec -T postgres psql -U postgres -d eduhub_bt02 < sql/02-seed.sql
docker compose exec -T postgres psql -U postgres -d eduhub_bt02 < sql/03-queries.sql

# Cài trực tiếp:
psql -U postgres -d eduhub_bt02 -f sql/01-schema.sql   # rồi 02-seed.sql, 03-queries.sql
```

Kết quả kỳ vọng của `03-queries.sql`: (a) 3 dòng (Lê Minh Khoa, Nguyễn Văn An, Trần Thị Bích Ngọc); (b) 4 dòng — Lập trình Web 3, Cơ sở dữ liệu 2, Lập trình Back End 2, Phát triển phần mềm hướng đối tượng 0; (c) 1 dòng (Huỳnh Quốc Bảo).

## Chạy API

Cần .NET SDK 10.

```bash
cd src
dotnet run                    # http://localhost:5000
```

Đổi kết nối bằng biến môi trường (không sửa mật khẩu thật vào tệp commit):

```bash
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=eduhub_bt02;Username=postgres;Password=postgres"
```

Thử nhanh: `curl -i http://localhost:5000/api/v1/courses/2/registrations`. Đủ các lệnh `curl` và mã trạng thái dự kiến nằm trong [`docs/requests.md`](docs/requests.md).

| Endpoint | Mã |
|---|---|
| `GET /api/v1/courses/{courseId}/registrations` | 200, 404 |
| `POST /api/v1/courses/{courseId}/registrations` | 201, 400, 404, 409 (trùng hoặc hết chỗ) |
| `PATCH /api/v1/registrations/{id}` | 200, 400, 404, 409 |

## Điểm đáng chú ý khi chấm

- Mọi câu SQL trong `src/` dùng tham số (`@courseId`), không nối chuỗi.
- Trùng đăng ký được bắt bằng ràng buộc `UNIQUE (member_id, course_id)` (mã lỗi PostgreSQL `23505`), không chỉ kiểm tra trước.
- Lỗi trả `application/problem+json`.
