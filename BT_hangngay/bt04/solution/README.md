# EduHub mini — Bài tập 04 (bản mẫu của giảng viên)

Môn **IN4533 — Lập trình Back End**. Bản giải mẫu cho [Bài tập 04](../../../02_Bai-tap/bai-tap-04-docker-nginx-kafka.html): API của Bài tập 02 chạy trong Docker, đứng sau Nginx (2 bản, chia tải), gửi sự kiện qua Kafka cho một worker gửi email.

```
Trình duyệt ──:8080──► nginx ──/──────► public/index.html
                         └──/api/──► api1 | api2 ──► postgres (volume pgdata)
                                          └──► kafka: registration-created ──► worker (group email-service)
```

```
src/                API (Minimal API .NET 10 + Npgsql + Confluent.Kafka producer)
worker/             EduHub.EmailWorker (BackgroundService, Kafka consumer) + Dockerfile
sql/                01-schema, 02-seed (như BT02), 03-email-log (chống gửi trùng)
nginx/eduhub.conf   reverse proxy, upstream 2 bản API, file tĩnh
public/index.html   trang tĩnh
docs/               docker.md, webserver.md, architecture.md (Phần 1, 2, 4)
Dockerfile          image API (multi-stage, non-root)
compose.yaml        nginx, api1, api2, postgres, kafka, kafka-init, worker
scripts/smoke.sh    kiểm tra nhanh qua cổng 8080
```

## Chạy

Cần Docker (Docker Desktop, OrbStack...). Không cần cài .NET hay PostgreSQL trên máy.

```bash
cp .env.example .env              # đổi DB_PASSWORD
docker compose up -d --build      # lần đầu mất vài phút để tải image
docker compose ps                 # kafka-init: Exited (0); các service khác Up/healthy
scripts/smoke.sh                  # 12 PASS
```

Mở `http://localhost:8080` để xem trang tĩnh. Chỉ cổng 8080 được publish; PostgreSQL và Kafka nằm trong mạng nội bộ của compose (không đụng PostgreSQL 5432 có sẵn trên máy).

```bash
curl -i http://localhost:8080/api/v1/courses/1/registrations           # 200, có header X-Instance
curl -i -X POST http://localhost:8080/api/v1/courses/4/registrations \
     -H 'Content-Type: application/json' -d '{"memberId":5}'          # 201
docker compose logs worker | grep 'Gửi email'                          # worker đã nhận sự kiện
```

`smoke.sh` đăng ký thành viên 5 vào khoá 4, 3, 2, 1 (chọn cặp còn trống), nên chạy được 4 lần trên một volume mới; sau đó `docker compose down -v && docker compose up -d`.

## Thử lại sự kiện (kiểm tra idempotent)

```bash
docker compose stop worker
docker compose exec kafka /opt/kafka/bin/kafka-consumer-groups.sh --bootstrap-server kafka:9092 \
  --group email-service --topic registration-created --reset-offsets --to-earliest --execute
docker compose start worker
docker compose logs worker | grep 'Bỏ qua sự kiện trùng'               # mọi sự kiện cũ bị bỏ qua, không gửi lại
```

Chạy `dotnet run` ngoài Docker (tuỳ chọn): `src/appsettings.Development.json` trỏ PostgreSQL `localhost:5432`, CSDL `eduhub`; Kafka phải chạy ở `localhost:9092`.

## Điểm đáng chú ý khi chấm

- **Dockerfile**: hai `FROM` (sdk → aspnet), chép `.csproj` + `restore` trước khi chép mã, `USER $APP_UID`, `EXPOSE 8080`, không có mật khẩu trong image. `.dockerignore` có `bin/`, `obj/`, `.env`.
- **compose**: `Host=postgres` (tên service, không phải `localhost`); `depends_on` với `condition: service_healthy`; `sql/` gắn vào `/docker-entrypoint-initdb.d` (chỉ chạy khi volume trống: sửa SQL rồi phải `down -v`); mật khẩu qua `${DB_PASSWORD}` trong `.env`, repo chỉ có `.env.example`.
- **appsettings.json không có `Urls`**: nếu để `"Urls": "http://localhost:5000"` như BT02 thì trong container Kestrel nghe `localhost:5000` và Nginx báo 502. Bản mẫu chuyển cổng dev sang `Properties/launchSettings.json`.
- **Nginx**: `proxy_pass http://eduhub_api;` không có `/` cuối nên giữ nguyên `/api/v1/...`; đủ `X-Forwarded-For`/`X-Forwarded-Proto`; `zone` trong `upstream` để các worker process của Nginx dùng chung một bộ đếm round robin (thiếu nó, vài lệnh `curl` có thể cùng rơi vào `api1`). Tệp gắn vào `/etc/nginx/conf.d/default.conf` để **thay** trang mặc định (gắn thành tên khác thì `default.conf` vẫn bắt `server_name localhost`).
- **ForwardedHeaders**: `UseForwardedHeaders()` đặt đầu pipeline, xoá `KnownIPNetworks`/`KnownProxies`. `GET /api/v1/whoami` cho thấy `remoteIp` là IP khách, không phải IP Nginx; `X-Forwarded-For` giả từ khách bị bỏ qua (`ForwardLimit = 1`).
- **Producer**: một `IProducer` singleton; `Key = memberId` (cùng học viên → cùng partition, như slide 2.8); `MessageTimeoutMs = 5000`. Publish **sau** khi INSERT thành công; Kafka chết thì API vẫn trả 201 sau khoảng 5 giây và ghi log lỗi (hệ thống thật dùng bảng outbox).
- **Consumer**: `EnableAutoCommit = false`, `Commit` **sau** khi xử lý; idempotent bằng `INSERT ... ON CONFLICT DO NOTHING` vào `email_log` trong cùng transaction với việc gửi. Bài dùng `HashSet` trong RAM vẫn đạt mức Cơ bản (mất khi worker khởi động lại).
- Topic tạo có chủ đích bằng `kafka-topics.sh` (service `kafka-init`, 3 partition); `KAFKA_AUTO_CREATE_TOPICS_ENABLE=false` nên quên tạo topic sẽ lộ ra ngay.
- Thư viện Java (`kafka-console-producer`) và librdkafka (`Confluent.Kafka`) băm key khác nhau, nên tin phát lại bằng console có thể vào partition khác; idempotent theo `registrationId` nên vẫn đúng.

## Dọn dẹp

```bash
docker compose down -v                                     # xoá container, network, volume
docker rmi eduhub-bt04-api:1.0 eduhub-bt04-worker:1.0      # xoá image đã build
```
