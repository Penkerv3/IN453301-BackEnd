# EduHub mini — Bài tập 03 (bản mẫu của giảng viên)

Môn **IN4533 — Lập trình Back End**. Bản giải mẫu cho [Bài tập 03](../../../02_Bai-tap/bai-tap-03-cache-baomat-test.html): API của BT02 (cùng schema và dữ liệu mẫu) thêm cache Redis, CORS, rate limiting, quản lý secret và một project kiểm thử xUnit.

```
sql/01-schema.sql   sql/02-seed.sql            # giống BT02 (CSDL eduhub_bt03)
src/EduHub.MiniApi/                            # Minimal API .NET 10 + Npgsql + Redis
  Program.cs                                   # cấu hình, CORS, rate limiting, HTTPS, endpoint
  Data/IEduHubRepository.cs, NpgsqlEduHubRepository.cs
  Caching/CourseService.cs                     # cache-aside + xoá cache
  Rules/RegistrationRules.cs                   # quy tắc nghiệp vụ thuần
tests/EduHub.MiniApi.Tests/                    # xUnit + Moq + WebApplicationFactory
docs/redis.md   docs/security.md
scripts/smoke.sh                               # kiểm tra nhanh bằng curl
docker-compose.yml  .env.example               # PostgreSQL 18 + Redis 7
```

## Chạy

Cần .NET SDK 10 và Docker.

```bash
cp .env.example .env                 # đặt POSTGRES_PASSWORD; đổi cổng nếu 5432/6379 đã bận
docker compose up -d                 # lần đầu tự chạy sql/01-schema.sql và sql/02-seed.sql

cd src/EduHub.MiniApi
dotnet user-secrets set "ConnectionStrings:Default" \
  "Host=localhost;Port=5432;Database=eduhub_bt03;Username=postgres;Password=<mật khẩu trong .env>"
dotnet run                           # http://localhost:5003 (môi trường Development)
```

Muốn dữ liệu sạch lại từ đầu: `docker compose down -v && docker compose up -d`.

| Endpoint | Mã | Ghi chú |
|---|---|---|
| `GET /api/v1/courses` | 200 | header `X-Cache: HIT` hoặc `MISS`; key `eduhub:courses:list`, TTL 60 giây |
| `POST /api/v1/courses/{courseId}/registrations` | 201, 400, 404, 409, 429 | xoá cache sau khi ghi |
| `PATCH /api/v1/registrations/{id}` | 200, 400, 404, 409, 429 | chỉ `pending→confirmed`, `pending→cancelled`, `confirmed→cancelled` |

## Kiểm thử

```bash
dotnet test                          # ở thư mục gốc (EduHub.Bt03.slnx): 28 test, không cần PostgreSQL/Redis
./scripts/smoke.sh                   # API đang chạy, CSDL vừa nạp mới
REDIS_SERVICE=redis ./scripts/smoke.sh   # thêm bước dừng Redis để thử fallback
```

`smoke.sh` kiểm tra: MISS rồi HIT; POST/PATCH xoá cache; preflight CORS đúng/sai origin; 429 dạng Problem Details; Redis dừng thì vẫn 200.

## Điểm đáng chú ý khi chấm

- **Cache-aside đúng thứ tự:** tra cache → MISS thì đọc DB → ghi cache kèm TTL. Ghi DB xong mới `RemoveAsync`, không ghi đè cache. Key có tiền tố (`InstanceName = "eduhub:"`).
- **Redis là thứ phụ:** lỗi Redis được bắt, ghi log `Warning` và đọc CSDL. Khi Redis dừng, mỗi request chậm thêm khoảng 1–2 giây (thời gian chờ kết nối); chấp nhận được ở mức bài tập. Bản mẫu bỏ bước ghi cache nếu bước đọc đã lỗi.
- **Xem key bằng redis-cli:** `IDistributedCache` lưu dạng hash, nên `GET eduhub:courses:list` báo `WRONGTYPE`. Dùng `EXISTS`, `TTL`, `HGET eduhub:courses:list data`. Sinh viên ghi `GET` ra `(nil)`/`WRONGTYPE` không phải lỗi bài làm.
- **CORS:** `WithOrigins` cụ thể, không `AllowAnyOrigin()`. `UseCors` đặt trước `UseRateLimiter`. Origin lạ vẫn nhận 204 nhưng **không có** `Access-Control-Allow-Origin`.
- **Rate limiting:** gắn bằng `.RequireRateLimiting("writes")` chỉ cho endpoint ghi; `GET` không bị giới hạn. 429 trả `application/problem+json` kèm `Retry-After`.
- **Secret:** `appsettings.json` không có `Password=`; mật khẩu nằm ở user-secrets hoặc `.env` (không commit). Kiểm tra lịch sử commit, không chỉ bản cuối.
- **HTTPS:** `UseHsts()` và `UseHttpsRedirection()` chỉ bật ngoài Development (đã thử ở Production: http trả 307, https có `Strict-Transport-Security`).
- **Kiểm thử:** unit test không đụng DB/Redis; integration test thay `IEduHubRepository` bằng bản giả và `IDistributedCache` bằng bộ nhớ trong nên chạy được trên máy không có Docker. Mỗi test tạo `ApiFactory` riêng để bộ đếm rate limit và cache không dính nhau.
