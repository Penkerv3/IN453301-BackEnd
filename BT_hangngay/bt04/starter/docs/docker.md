# Phần 1 — Docker

<!-- TODO(bt04-1.3) -->

## Lệnh đã dùng

| Việc | Lệnh |
|---|---|
| Build image API | `docker build -t eduhub-bt04-api:1.0 .` |
| Dựng và chạy cả hệ thống | `cp .env.example .env` (sửa `DB_PASSWORD`) rồi `docker compose up -d --build` |
| Xem log một service | `docker compose logs -f api1` · `docker compose logs -f worker` |
| Dừng, giữ dữ liệu | `docker compose down` |
| Dừng, xoá cả volume | `docker compose down -v` |

## Chứng minh dữ liệu còn sau `down` / `up`

Dán lệnh và kết quả: tạo một đăng ký → `docker compose down` → `docker compose up -d` → đọc lại vẫn thấy.

```text
$ curl -s -X POST localhost:8080/api/v1/courses/4/registrations -H 'Content-Type: application/json' -d '{"memberId":5}'
{"id":8,"memberId":5,"courseId":4,"status":"pending"}

$ docker compose down          # xoá container và network, KHÔNG xoá volume pgdata
$ docker compose up -d
$ curl -s localhost:8080/api/v1/courses/4/registrations
[{"id":8,"memberId":5,"memberName":"Huỳnh Quốc Bảo","courseId":4,"status":"pending"}]
```

Giải thích ngắn vì sao dữ liệu còn, và khi nào thì mất:

Dữ liệu còn vì nó nằm trong named volume `eduhub-bt04_pgdata`, có vòng đời riêng, không thuộc container. Lần `up` thứ hai, volume đã có dữ liệu nên các tệp trong `sql/` không chạy lại. Chỉ `docker compose down -v` mới xoá volume; lần `up` sau CSDL được tạo lại từ `sql/` và đăng ký vừa tạo sẽ mất.
