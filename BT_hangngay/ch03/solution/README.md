# EduHub.Api — Ch03C (solution)

Bản mẫu chương 3 phần C môn **IN4533 — Lập trình Back End**: EduHub.Api của Ch03A (ASP.NET Core Controller-based, .NET 10, EF Core 10 + PostgreSQL) cộng **log** (Serilog, correlation id), **test** (xUnit, Moq, WebApplicationFactory, Postman/Newman) và **deploy** (Dockerfile multi-stage, Docker Compose, GitHub Actions). Không có cache hay JWT (đó là Ch03B).

Công nghệ: .NET 10 · EF Core 10 + Npgsql 10 · Serilog.AspNetCore 11 · xUnit 2.9 · Moq 4 · `Microsoft.AspNetCore.Mvc.Testing` 10 · EF Core InMemory 10 · coverlet · PostgreSQL 18 · Docker/Compose · GitHub Actions.

## Cấu trúc

```
EduHub.slnx
src/EduHub.Api/            Controllers, Dtos, Services, Domain, Data, Mapping, Middleware, Migrations
tests/EduHub.Api.Tests/    Unit/, Integration/, Logging/, Support/
postman/                   eduhub.postman_collection.json, eduhub.postman_environment.json
scripts/smoke.sh           kiểm tra nhanh bằng curl
Dockerfile, .dockerignore, docker-compose.yml, .env.example
.github/workflows/ci.yml
```

## Yêu cầu

- .NET SDK 10; Docker (PostgreSQL và phần deploy); Node.js (chỉ để chạy Newman bằng `npx`).

## Chạy khi phát triển (dotnet run)

```bash
docker run -d --name eduhub-pg -e POSTGRES_PASSWORD=postgres -p 5432:5432 postgres:18   # hoặc dùng PostgreSQL có sẵn
dotnet run --project src/EduHub.Api     # Development: tự tạo CSDL eduhub_ch03c, áp dụng migration, nạp dữ liệu mẫu
```

- API: `http://localhost:5082` (cổng nằm trong `src/EduHub.Api/Properties/launchSettings.json`, chỉ dùng cho `dotnet run`) · Scalar: `/scalar/v1` · sức khoẻ: `/health`.
- Chuỗi kết nối nằm trong `appsettings.json`; dùng CSDL khác: `export ConnectionStrings__Default="Host=...;Database=...;Username=...;Password=..."` (không commit mật khẩu thật).
- Log: Console (có `{CorrelationId}`) và tệp JSON mỗi ngày một tệp ở `src/EduHub.Api/logs/eduhub-YYYYMMDD.json` (đã được `.gitignore`). `LogFile:Path` rỗng thì tắt sink File.

```bash
curl -i http://localhost:5082/api/courses -H "X-Correlation-Id: demo-001"   # header trả lại demo-001, log mang demo-001
scripts/smoke.sh                       # 32 kiểm tra; cần API đang chạy ở Development trên CSDL trống
```

## Test

```bash
dotnet test                                                   # 64 test (không cần PostgreSQL hay Docker)
dotnet test --collect:"XPlat Code Coverage" --results-directory ./coverage     # kèm coverage
npx -y newman run postman/eduhub.postman_collection.json -e postman/eduhub.postman_environment.json   # API chạy thật, 18 request
```

- **Unit** (`Unit/`): `CourseService` với `Mock<ICourseRepository>` (`Setup`, `Verify`, `Theory`); `RegistrationService` với EF InMemory và `FakeClock`.
- **Integration** (`Integration/`): `ApiFactory : WebApplicationFactory<Program>` chạy cả API trong bộ nhớ, thay PostgreSQL bằng EF Core **InMemory** (gỡ cả `DbContextOptions<AppDbContext>` và `IDbContextOptionsConfiguration<AppDbContext>`). Chọn InMemory vì chạy ổn định ở mọi máy và trên CI, không cần Docker. Hạn chế: InMemory không có ràng buộc duy nhất/khoá ngoại và không dịch `EF.Functions.ILike`, nên tìm kiếm `?search=` được kiểm bằng `smoke.sh` và Postman trên PostgreSQL thật.
- **Log** (`Logging/`): `CapturingSink` giữ sự kiện Serilog trong bộ nhớ để kiểm tra enricher, correlation id, và việc không log dữ liệu nhạy cảm.
- **Postman**: `postman/` chứa collection (18 request, `pm.test`, biến collection chuyền `id`) và environment `local` (`baseUrl = http://localhost:5082`). Newman cần API đang chạy; chạy lặp lại được vì mỗi lần có mã `runId` riêng.

## Chạy bằng Docker

```bash
cp .env.example .env                       # đổi DB_PASSWORD; .env bị .gitignore
docker compose up -d --build --wait        # build image, PostgreSQL healthy, rồi tới api
curl http://localhost:5082/health          # Healthy
SKIP_LOGFILE=1 scripts/smoke.sh            # container chỉ log ra Console nên bỏ qua kiểm tra tệp log
docker compose logs -f api                 # log Serilog có correlation id
docker compose down                        # dừng và xoá container (thêm -v để xoá cả volume dữ liệu)
```

- Dịch vụ `api` (cổng máy 5082 → 8080 trong container) và `postgres` (5433 → 5432) cùng network `backend`; api đợi PostgreSQL `healthy` mới khởi động. Tên dự án `eduhub-ch03c`, container `eduhub-ch03c-api` / `eduhub-ch03c-postgres`, volume `eduhub-ch03c_pgdata`.
- Mật khẩu chỉ đến từ `.env` (`${DB_PASSWORD:?...}`): thiếu thì Compose từ chối chạy. Không có bí mật trong `Dockerfile` hay image.
- Compose bật `Database__AutoMigrate` và `Database__Seed` để demo chạy ngay; môi trường thật áp dụng migration thành một bước riêng.
- Healthcheck của api dùng `bash` và `/dev/tcp` vì image `aspnet` không có `curl`. Image cuối chạy bằng người dùng `app`, không phải root.

## CI (GitHub Actions)

`.github/workflows/ci.yml` chạy khi push hoặc mở pull request vào `main`: `test` (restore, build, `dotnet test` + coverage) → `api-test` (Compose + `curl /health` + Newman) → `docker` (build image). Job nào đỏ thì job sau không chạy. Workflow chưa chạy trên GitHub (chỉ chạy được các lệnh tương đương ở máy).

## Điểm đáng chú ý

- Cấu hình Serilog nằm ở `Program.cs`: `UseSerilog(preserveStaticLogger: true, ...)` cho phép nhiều host trong một tiến trình test; `UseSerilogRequestLogging(o => o.Logger = ...)` dùng logger của host.
- `CorrelationIdMiddleware` phải đặt **trước** `UseSerilogRequestLogging`; giá trị client gửi chỉ được nhận khi ngắn và an toàn (chống chèn dòng giả vào log).
- Service ghi log bằng message template (`{CourseId}`), `Warning` cho lỗi nghiệp vụ, không log email hay họ tên.
- Danh sách nhiệm vụ và tiêu chí chấm: xem `TASKS.md`.
