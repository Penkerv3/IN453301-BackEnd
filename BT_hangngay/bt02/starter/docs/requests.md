# Lệnh kiểm thử API (curl)

<!-- TODO(bt02-3.1): tối thiểu 4 lệnh curl tương ứng 4 chức năng ở docs/api.md, kèm mã trạng thái dự kiến. -->

| # | Chức năng | Lệnh | Mã dự kiến |
|---|---|---|---|
| 1 | Danh sách đăng ký của khoá 2 | `curl -i http://localhost:5000/api/v1/courses/2/registrations` | 200 |
| 2 | Tạo đăng ký (thành viên 4 vào khoá 3) | xem bên dưới | 201 |
| 3 | Tạo đăng ký trùng (chạy lại lệnh 2) | xem bên dưới | 409 |
| 4 | Xác nhận phiếu 2 | xem bên dưới | 200 |
| 5 | Huỷ phiếu 2 | xem bên dưới | 200 |
| 6 | Xác nhận phiếu đã huỷ (phiếu 4) | xem bên dưới | 409 |
| 7 | Khoá học không tồn tại | `curl -i http://localhost:5000/api/v1/courses/99/registrations` | 404 |
| 8 | `memberId` sai | xem bên dưới | 400 |

```bash
# 1. GET danh sách — 200
curl -i http://localhost:5000/api/v1/courses/2/registrations   # 200

# 2. POST tạo đăng ký — 201 Created, header Location
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" -d '{"memberId": 4}'

# 3. POST lần hai (cùng thành viên, cùng khoá) — 409 Conflict (problem+json)
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" -d '{"memberId": 4}'

# 4. PATCH xác nhận — 200
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
     -H "Content-Type: application/json" -d '{"status": "confirmed"}'

# 5. PATCH huỷ — 200
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
     -H "Content-Type: application/json" -d '{"status": "cancelled"}'

# 6. PATCH phiếu đã huỷ (phiếu 4 trong dữ liệu mẫu) — 409
curl -i -X PATCH http://localhost:5000/api/v1/registrations/4 \
     -H "Content-Type: application/json" -d '{"status": "confirmed"}'

# 7. GET khoá học không tồn tại — 404
curl -i http://localhost:5000/api/v1/courses/99/registrations

# 8. POST memberId không hợp lệ — 400
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" -d '{"memberId": 0}'
```
