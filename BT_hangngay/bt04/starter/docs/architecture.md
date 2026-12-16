# Phần 4 — Kiến trúc

## Sơ đồ lớp

<!-- TODO(bt04-4): vẽ (ASCII, Mermaid hoặc ảnh) sơ đồ 3 lớp hoặc Clean Architecture cho EduHub mini,
     và chỉ ra mỗi đoạn code hiện có trong src/Program.cs thuộc lớp nào -->

Kiến trúc 3 lớp (lớp trên gọi lớp dưới, không gọi ngược):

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

| Đoạn code hiện có trong `src/Program.cs` | Thuộc lớp |
|---|---|
| `api.MapGet/MapPost/MapPatch(...)`, kiểm tra `memberId`/`status`, `Results.Created`, `NotFound(...)`, `Conflict(...)` | Presentation |
| Kiểm tra `COUNT(r.id) >= c.capacity`, chặn đổi phiếu `cancelled` | Business |
| `NpgsqlCommand` + `@courseId`, `CourseExists`, `MemberExists`, `ExistsAsync` | Data |
| `Messaging/RegistrationEventPublisher.cs` | Data (Infrastructure theo Clean Architecture) |

## Command và Query

| Endpoint | Command hay Query | Tên |
|---|---|---|
| `GET /api/v1/courses/{courseId}/registrations` | Query | `GetCourseRegistrationsQuery` |
| `POST /api/v1/courses/{courseId}/registrations` | Command | `RegisterForCourseCommand` |
| `PATCH /api/v1/registrations/{id}` | Command | `ConfirmRegistrationCommand` (`status = confirmed`) / `CancelRegistrationCommand` (`status = cancelled`) |

## Aggregate

<!-- TODO(bt04-4): nêu một Aggregate (Aggregate Root, entity con, aggregate khác chỉ tham chiếu bằng Id)
     và ít nhất hai luật nhất quán mà nó giữ -->

- **Aggregate Root:** `Course`.
- **Entity con:** `Registration` (phiếu đăng ký nằm trong khoá học).
- **Aggregate khác chỉ tham chiếu bằng Id:** `Member` — `Course` chỉ giữ `MemberId`.

Luật nhất quán `Course` giữ:

1. Số phiếu chưa huỷ không vượt quá `Capacity`.
2. Mỗi `MemberId` chỉ có một phiếu trong khoá (PostgreSQL cũng bảo vệ bằng `UNIQUE (member_id, course_id)`).
3. Phiếu đã `cancelled` không đổi trạng thái được nữa.
