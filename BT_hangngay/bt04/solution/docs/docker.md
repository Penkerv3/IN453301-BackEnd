# Phần 1 — Docker

## Lệnh đã dùng

| Việc | Lệnh |
|---|---|
| Tạo tệp bí mật (một lần) | `cp .env.example .env` rồi sửa `DB_PASSWORD` |
| Build image API riêng lẻ | `docker build -t eduhub-bt04-api:1.0 .` |
| Dựng và chạy cả hệ thống | `docker compose up -d --build` |
| Xem trạng thái | `docker compose ps` |
| Xem log | `docker compose logs -f api1` · `docker compose logs -f worker` |
| Vào PostgreSQL | `docker compose exec postgres psql -U eduhub eduhub` |
| Dừng, giữ dữ liệu | `docker compose down` |
| Dừng, xoá cả volume | `docker compose down -v` |

## Dockerfile multi-stage

- Giai đoạn `build` dùng `mcr.microsoft.com/dotnet/sdk:10.0` (khoảng 1,3 GB) để `restore` và `publish`.
- Giai đoạn cuối chỉ chép thư mục `publish` sang `mcr.microsoft.com/dotnet/aspnet:10.0` (khoảng 380 MB), không có SDK, không có mã nguồn.
- Chép `.csproj` rồi `dotnet restore` trước khi chép mã: sửa code không làm tải lại gói NuGet.
- `USER $APP_UID`: tiến trình chạy bằng người dùng không phải root.
- `EXPOSE 8080`, không có connection string trong image; compose truyền vào qua biến môi trường.
- `.dockerignore` loại `bin/`, `obj/`, `.git/`, `.env` nên mật khẩu không lọt vào image.

## compose.yaml

- `api1`, `api2` dùng `Host=postgres` (tên service) chứ không dùng `localhost`: trong container, `localhost` là chính container đó.
- `postgres` có `healthcheck` (`pg_isready`); API `depends_on` với `condition: service_healthy` nên chỉ khởi động khi CSDL đã nhận kết nối.
- Thư mục `sql/` gắn vào `/docker-entrypoint-initdb.d`: image PostgreSQL chạy `01-schema.sql`, `02-seed.sql`, `03-email-log.sql` theo thứ tự tên, **chỉ lần đầu** khi volume còn trống.
- Mật khẩu nằm trong `.env` (đã có trong `.gitignore`); repo chỉ có `.env.example`.
- Chỉ Nginx publish cổng ra máy (`8080:80`); PostgreSQL, Kafka, API chỉ nằm trong network của compose.

## Chứng minh dữ liệu còn sau down/up

```text
$ curl -s -X POST localhost:8080/api/v1/courses/4/registrations -H 'Content-Type: application/json' -d '{"memberId":5}'
{"id":8,"memberId":5,"courseId":4,"status":"pending"}

$ docker compose down          # xoá container và network, KHÔNG xoá volume pgdata
$ docker compose up -d
$ curl -s localhost:8080/api/v1/courses/4/registrations
[{"id":8,"memberId":5,"memberName":"Huỳnh Quốc Bảo","courseId":4,"status":"pending"}]
```

Dữ liệu còn vì nó nằm trong volume `eduhub-bt04_pgdata`, có vòng đời riêng, không thuộc container. Lần `up` thứ hai, volume đã có dữ liệu nên các tệp trong `sql/` không chạy lại. Chỉ `docker compose down -v` mới xoá volume; lần `up` sau CSDL được tạo lại từ `sql/`.
