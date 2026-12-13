# Lệnh kiểm thử API (curl)

Chạy API (xem `README.md`) ở `http://localhost:5000`, đã nạp `sql/02-seed.sql`. Thêm `-i` để xem mã trạng thái và header.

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
curl -i http://localhost:5000/api/v1/courses/2/registrations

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

# 8. POST memberId không hợp lệ — 400
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" -d '{"memberId": 0}'
```

Khoá 4 (`Phát triển phần mềm hướng đối tượng`) chỉ có 2 chỗ: sau hai lần `POST` thành công (thành viên 1 và 2), lần thứ ba (thành viên 3) trả `409` với tiêu đề `Course is full`.

Chạy lại từ đầu: nạp lại dữ liệu bằng cách tạo CSDL mới rồi chạy ba tệp trong `sql/` (xem `README.md`).
