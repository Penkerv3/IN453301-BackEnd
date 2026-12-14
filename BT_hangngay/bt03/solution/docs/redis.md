# Phần 1.1 — Redis bằng Docker và redis-cli

## Dựng Redis

Bài mẫu dùng `docker compose up -d` (dịch vụ `redis`, ảnh `redis:7`). Có thể chạy riêng như slide:

```bash
docker run -d --name eduhub-redis -p 6379:6379 redis:7
docker exec -it eduhub-redis redis-cli      # với compose: docker compose exec redis redis-cli
```

## Lệnh đã chạy và kết quả

Kết quả chép lại từ máy của giảng viên (redis-cli 7.4). Ảnh chụp tương ứng đặt ở `docs/images/redis-cli.png`.

| Lệnh | Kết quả | Ý nghĩa |
|---|---|---|
| `PING` | `PONG` | Redis đang chạy |
| `SET course:1 "Lap trinh Back End"` | `OK` | ghi một key |
| `GET course:1` | `"Lap trinh Back End"` | đọc lại |
| `EXPIRE course:1 60` | `(integer) 1` | đặt TTL 60 giây (1 = key tồn tại) |
| `TTL course:1` | `(integer) 60` (gõ lại vài giây sau: 57, 52…) | số giây còn sống |
| `SET otp:42 "123456" EX 5` | `OK` | ghi kèm TTL 5 giây ngay trong lệnh `SET` |
| `GET otp:42` (sau hơn 5 giây) | `(nil)` | key tự biến mất khi hết hạn |
| `INCR views:course:1` (gõ 2 lần) | `(integer) 1`, rồi `(integer) 2` | bộ đếm tăng nguyên tử |
| `DEL course:1` | `(integer) 1` | xoá 1 key |
| `GET course:1` | `(nil)` | đã xoá |
| `TTL course:1` | `(integer) -2` | -2: không có key; -1: có key nhưng không hạn |

## Key của API trong Redis

Sau khi gọi `GET /api/v1/courses`:

```text
> SCAN 0 MATCH eduhub:*
1) "0"
2) 1) "eduhub:courses:list"
> TYPE eduhub:courses:list
hash
> TTL eduhub:courses:list
(integer) 60
> HGET eduhub:courses:list data
"[{\"Id\":1,\"Title\":\"L\\u1EADp tr\\u00ECnh Web\",\"Capacity\":40,\"Registered\":3}, ...]"
```

`IDistributedCache` của Microsoft lưu mỗi mục dưới dạng **hash** (trường `data` chứa JSON, `absexp` chứa hạn dùng), nên `GET eduhub:courses:list` báo `WRONGTYPE`. Dùng `EXISTS`, `TTL`, `HGET ... data` để xem. Sau một lệnh `POST`/`PATCH` thành công, `EXISTS eduhub:courses:list` trả `(integer) 0`.
