# Ch03C — Danh sách nhiệm vụ (tài liệu cho giảng viên)

Dự án: **EduHub.Api** · Chương 3 phần C — Log, Test và Deploy (.NET 10, EF Core 10, PostgreSQL, Serilog, xUnit, Moq, Postman/Newman, Docker, GitHub Actions). Nền là `ch03a/solution` (CRUD khoá học, thành viên, đăng ký); Ch03C không dùng cache hay JWT của Ch03B.
Mã nhiệm vụ dùng chung cho `de-bai.html`, `rubric.html`, các `// TODO(ch3c-Tk)` trong `starter/` và tệp này; `scripts/smoke.sh` và các lớp test có sẵn trong starter in/đặt kết quả theo cùng mã.

Tổng điểm bắt buộc: **100**. Challenge là điểm thưởng, cộng tối đa **10**.

## Cấu trúc

```
EduHub.slnx
src/EduHub.Api/              dự án API (cổng 5082)
tests/EduHub.Api.Tests/      xUnit + Moq + WebApplicationFactory (InMemory)
postman/                     collection + environment (chạy bằng Newman)
scripts/smoke.sh             kiểm tra nhanh bằng curl (API đang chạy)
Dockerfile, .dockerignore, docker-compose.yml, .env.example
.github/workflows/ci.yml
```

Starter đã có sẵn: toàn bộ mã Ch03A (Controller, Service, Repository, EF Core, `Migrations/`), cả hai dự án `.csproj` với đủ gói NuGet (Serilog, HealthChecks, xUnit, Moq, Mvc.Testing, EF InMemory, coverlet), `appsettings*.json` (có `LogFile:Path`, `Database:AutoMigrate`, `Database:Seed`), lớp hỗ trợ test (`ApiFactory`, `CapturingSink`, `ListLogger<T>`, `FakeClock`, `TestDb`, `Json`), các test có sẵn cho T1, T2, T5, `scripts/smoke.sh`, `postman/` (environment và request 01), `.env.example`, `docker-compose.yml` (chỉ PostgreSQL). Starter `dotnet build` xanh, 0 cảnh báo; `dotnet test` đỏ ở đúng các phần TODO.

| Mã | Cấp | Điểm gợi ý | Mô tả | Tệp | Tiêu chí đạt |
|---|---|---|---|---|---|
| ch3c-T1 | Warm-up | 15 | Serilog trong `Program.cs`: `UseSerilog` (`preserveStaticLogger: true`), mức tối thiểu và `Override` (`Microsoft.AspNetCore`, `Microsoft.EntityFrameworkCore`; Development mở log SQL), `ReadFrom.Services`, enricher `FromLogContext`, `WithMachineName`, `WithProperty("Application", ...)`, sink Console (template có `{CorrelationId}`) và File (`CompactJsonFormatter`, mỗi ngày một tệp, `retainedFileCountLimit`; `LogFile:Path` rỗng thì tắt sink File), `UseSerilogRequestLogging` với `o.Logger` lấy từ DI. | `Program.cs` | `SerilogSetupTests` xanh (2); `smoke.sh` nhóm T1 xanh (5): tệp `logs/eduhub-*.json` có dòng JSON gọn, có `Application`, `MachineName`, `RequestPath`; log ra Console có giờ, mức, nội dung. |
| ch3c-T2 | Applied | 15 | `CorrelationIdMiddleware` (dùng lại `X-Correlation-Id` hợp lệ — tối đa 64 ký tự, chỉ chữ/số/`-`/`_` — nếu không thì tạo `Guid` dạng `N`; ghi vào header phản hồi; `LogContext.PushProperty`), đặt **trước** request logging; `ILogger<T>` trong ba service: message template `{Name}` (không nối chuỗi), đúng mức (`Warning` cho 404/409, `Information` cho thành công), **không** log email hay họ tên. | `Middleware/CorrelationIdMiddleware.cs`, `Program.cs`, `Services/*.cs` | `CorrelationIdTests` xanh (7), `ServiceLoggingTests` xanh (5); `smoke.sh` nhóm T2 xanh (7): header sinh/echo/thay giá trị lạ, mọi dòng log của một request cùng `CorrelationId`, template `Created course {CourseId} {Title}` có trong tệp log, email của thành viên thử không có trong tệp log. |
| ch3c-T3 | Applied | 20 | Unit test bằng xUnit + Moq: `CourseServiceTests` (mock `ICourseRepository`: `Setup`, `Verify` với `Times.Once`/`Times.Never`, `[Theory]` + `[InlineData]` cho cắt khoảng trắng) và `RegistrationServiceTests` (InMemory + `FakeClock`: đăng ký, trùng, hết chỗ bỏ qua phiếu huỷ, 404, các chuyển trạng thái). Mẫu Arrange–Act–Assert, tên `Hàm_TìnhHuống_KếtQuả`. | `tests/EduHub.Api.Tests/Unit/*.cs` | Không còn `Assert.Fail("TODO`; mọi test trong `Unit/` xanh; mỗi test kiểm tra một hành vi; có ít nhất 2 `[Theory]` và dùng `Verify` ở nhiều hơn một test; ghi nhận số test (solution mẫu: 23). Kiểm tra độ nhạy: sửa tạm solution (bỏ `Trim()`, cho phép cancelled → confirmed) thì test của sinh viên phải đỏ. |
| ch3c-T4 | Applied | 20 | Integration test bằng `WebApplicationFactory<Program>` (ca thành công và các ca 400/404/409 của khoá học, thành viên, đăng ký) và Postman collection `postman/eduhub.postman_collection.json` (≥ 12 request, `pm.test`, biến collection chuyền `id`, ≥ 3 loại lỗi, chạy lặp lại được) chạy được bằng Newman. | `tests/EduHub.Api.Tests/Integration/*.cs`, `postman/` | Không còn `Assert.Fail("TODO`; mọi test trong `Integration/` xanh (solution mẫu: 26 test; `HealthTests` thuộc T5); `npx -y newman run postman/eduhub.postman_collection.json -e postman/eduhub.postman_environment.json` thoát mã 0 khi API chạy trên CSDL thật (solution mẫu: 18 request, 38 assertion). |
| ch3c-T5 | Applied | 15 | `/health` kiểm tra database (`AddHealthChecks().AddDbContextCheck`, `MapHealthChecks`); `Dockerfile` multi-stage (SDK 10.0 build → aspnet 10.0 final, copy `.csproj` trước để cache restore, `ASPNETCORE_URLS`, chạy bằng `$APP_UID`, không có bí mật); `.dockerignore`. | `Program.cs`, `Dockerfile`, `.dockerignore` | `HealthTests` xanh; `docker build -t eduhub-api:ch03c .` thành công; `docker run --rm eduhub-api:ch03c id` hoặc `docker inspect` cho thấy không chạy bằng root; image không chứa `bin/`, `obj/`, `.env`. |
| ch3c-T6 | Applied | 15 | `docker-compose.yml` thêm dịch vụ `api` (build, cổng, biến môi trường `ConnectionStrings__Default`, `Database__AutoMigrate`, `Database__Seed`, `LogFile__Path`, `depends_on` với `service_healthy`, healthcheck của api); mật khẩu lấy từ `.env` (`${DB_PASSWORD:?...}`), không viết cứng; `.github/workflows/ci.yml` (kích hoạt `push` và `pull_request` vào `main`; job `test`: restore, build, test + coverage; job `docker`: build image, chỉ chạy khi `test` xanh). | `docker-compose.yml`, `.github/workflows/ci.yml` | `DB_PASSWORD=... docker compose up -d --build --wait` đưa cả hai dịch vụ về `healthy`; `curl localhost:5082/health` trả `Healthy`; `SKIP_LOGFILE=1 scripts/smoke.sh` xanh trên container (bỏ qua nhóm kiểm tra tệp log); không có mật khẩu thật trong tệp commit; `ci.yml` hợp lệ (đúng cú pháp, có `needs`). |
| ch3c-T7 | Challenge | ≤ 10 | Chọn một: (a) sink Seq (`Serilog.Sinks.Seq`) và dịch vụ Seq trong Compose, lọc được theo `CorrelationId`; (b) coverage ≥ 60% với báo cáo (ReportGenerator hoặc số liệu trong README) và job CI tải báo cáo lên; (c) job `api-test` trong CI: `docker compose up --wait` + `curl /health` + Newman; (d) job đẩy image lên `ghcr.io` chỉ khi push vào `main`. | tuỳ chọn | README có hướng dẫn chạy lại được; kiểm tra của T1–T6 vẫn xanh. (Solution mẫu đã có job `api-test` của hướng (c) và upload coverage của hướng (b) nhưng không có Seq hay đẩy image.) |

## Điểm kiểm chứng của solution mẫu (đã chạy thật)

- `dotnet build`: 0 cảnh báo, 0 lỗi (cả solution).
- `dotnet test`: **64 test xanh** (Logging 14, Unit 23, Integration 27). Chạy 4 lần liên tiếp đều xanh.
- `scripts/smoke.sh` trên PostgreSQL thật (`dotnet run`, Development, CSDL trống): **32/32** (T1 5, T2 7, T5 1, kiểm tra nền 19).
- Newman: 18 request, 38 assertion, 0 lỗi (chạy hai lần liên tiếp đều xanh).
- Coverage (`--collect:"XPlat Code Coverage"`): 33,8% số dòng, đã tính cả `Migrations/` do EF sinh; solution mẫu **chưa đạt** mục tiêu 60% của slide và CI không ép ngưỡng nào. Ngưỡng 60% là nội dung của Challenge T7(b).
- Docker: xem `README.md` mục "Chạy bằng Docker" (đã chạy `docker build`, `docker compose up -d --wait`, `curl /health`, `smoke.sh`).

## Ghi chú chấm

- **Vì sao integration test dùng EF Core InMemory** (không dùng SQLite hay Testcontainers): chạy ngay trên máy sinh viên và trên runner GitHub mà không cần Docker hay PostgreSQL; ổn định (mỗi `ApiFactory` có CSDL riêng, đặt tên bằng `Guid`). Giới hạn đã biết: InMemory không có chỉ mục duy nhất, khoá ngoại, `CHECK` và không dịch được `EF.Functions.ILike`; vì thế tìm kiếm `?search=` và ràng buộc của CSDL được kiểm bằng `smoke.sh` và Postman trên PostgreSQL thật, không bằng test trong dự án test.
- `ApiFactory` đặt môi trường `Testing` (không Development) nên `Program.cs` không migrate/seed; test tự nạp dữ liệu mẫu bằng `factory.SeedAsync()`.
- **EF Core 9+**: gỡ cả `DbContextOptions<AppDbContext>` lẫn `IDbContextOptionsConfiguration<AppDbContext>`, nếu không Npgsql còn đó và mọi request trả 500 (đã có trong `ApiFactory`, khớp slide 3.10).
- **Serilog và nhiều host trong một tiến trình**: `UseSerilogRequestLogging` mặc định ghi qua `Log.Logger` tĩnh; khi nhiều `WebApplicationFactory` chạy song song, dòng log request lọt sang host khác và test chớp tắt. Vì vậy `UseSerilog(preserveStaticLogger: true, ...)` và `o.Logger = ...` lấy từ DI. Test chờ dòng log tóm tắt bằng `CapturingSink.WaitForAsync` vì dòng này được ghi sau khi phản hồi đã gửi đi.
- Healthcheck của container `api` dùng `bash` và `/dev/tcp` vì image `aspnet` không có `curl`/`wget`.
- Compose đặt tên dự án `eduhub-ch03c`, container `eduhub-ch03c-api` / `eduhub-ch03c-postgres`, cổng api 5082, PostgreSQL ra máy chủ ở 5433 (đổi bằng `API_PORT`, `DB_PORT` trong `.env`) để không đụng PostgreSQL cục bộ cổng 5432. Slide có thêm Redis trong Compose vì ShopApi dùng cache; EduHub của Ch03C không dùng cache nên không có Redis.
- Slide có sink Seq; solution mẫu chỉ có Console và File (đề yêu cầu hai sink này), Seq là Challenge T7(a).
- Trừ điểm ở nhiệm vụ tương ứng: log mật khẩu, email hoặc chuỗi kết nối (T2, 0 điểm mục "không log dữ liệu nhạy cảm"); mật khẩu viết cứng trong `Dockerfile`, `docker-compose.yml` hoặc `ci.yml` (T5/T6 và trừ 5 điểm); test gọi `Assert.True(true)` hoặc không có `Assert`; test dùng PostgreSQL thật chung của máy (T3/T4); sửa `scripts/smoke.sh`, `DbSeeder`, các test có sẵn của T1/T2/T5 hoặc `Support/` để test xanh.
- Starter đỏ khi mới tải: `dotnet test` có nhiều test đỏ (T1, T2, T5, và các `Assert.Fail("TODO(ch3c-T3/T4)")`); đó là bình thường.
