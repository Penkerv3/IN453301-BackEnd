# Phần 4 — Kiến trúc

## Sơ đồ lớp đề xuất cho EduHub mini

Hiện mọi thứ nằm trong `src/Program.cs`. Tách theo kiến trúc 3 lớp (lớp trên gọi lớp dưới, không gọi ngược):

```text
Presentation   Program.cs: MapGet/MapPost/MapPatch          nhận request, kiểm tra đầu vào, trả mã HTTP + JSON
     │
     ▼
Business       RegistrationService                          luật: khoá còn chỗ, không đăng ký trùng,
     │                                                      phiếu cancelled không đổi được
     ▼
Data           RegistrationRepository (Npgsql)              câu SQL có tham số
               KafkaRegistrationEventPublisher              gửi sự kiện registration-created
```

| Đoạn code hiện có | Thuộc lớp |
|---|---|
| `api.MapPost(...)`, `Results.Created`, `NotFound(...)`, `Conflict(...)` | Presentation |
| Kiểm tra `COUNT(r.id) >= c.capacity`, chặn đổi phiếu `cancelled` | Business |
| `NpgsqlCommand` + `@courseId`, `CourseExists`, `MemberExists` | Data |
| `Messaging/RegistrationEventPublisher.cs` | Data (Infrastructure theo Clean Architecture) |

Theo Clean Architecture: `Domain` (Course, Registration, luật) ← `Application` (use case, interface `IRegistrationRepository`, `IRegistrationEventPublisher`) ← `Infrastructure` (Npgsql, Kafka) và `Api` (endpoint, DI). Interface đã có sẵn: `IRegistrationEventPublisher` ở lớp trong, `KafkaRegistrationEventPublisher` ở lớp ngoài.

## Command và Query (CQRS)

| Endpoint | Loại | Tên |
|---|---|---|
| `GET /api/v1/courses/{courseId}/registrations` | Query | `GetCourseRegistrationsQuery` |
| `GET /api/v1/whoami` | Query | `WhoAmIQuery` |
| `POST /api/v1/courses/{courseId}/registrations` | Command | `RegisterForCourseCommand` |
| `PATCH /api/v1/registrations/{id}` (`confirmed`) | Command | `ConfirmRegistrationCommand` |
| `PATCH /api/v1/registrations/{id}` (`cancelled`) | Command | `CancelRegistrationCommand` |

Command đổi dữ liệu, trả rỗng hoặc id (ở đây trả phiếu vừa tạo); Query chỉ đọc, trả DTO, có thể đọc bằng SQL gọn không qua Aggregate.

## Aggregate

**Course** là Aggregate Root; **Registration** là entity con; **Member** là Aggregate khác, Course chỉ giữ `MemberId`.

Luật nhất quán Course giữ:

1. Số phiếu chưa huỷ không vượt quá `Capacity`.
2. Mỗi `MemberId` chỉ có một phiếu trong khoá.
3. Phiếu đã `cancelled` không đổi trạng thái được nữa.

Mọi thay đổi phiếu phải đi qua `Course.Enroll(memberId)` / `Course.Cancel(registrationId)` nên luật nằm một chỗ, không rải ở nhiều endpoint. Trong bài, luật 2 còn được PostgreSQL bảo vệ bằng `UNIQUE (member_id, course_id)`.
