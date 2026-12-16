# Phần 2 — Web server

## 2.1 Reverse proxy

Nginx là cổng vào duy nhất (`http://localhost:8080`). Khối `location /api/` chuyển request sang nhóm `eduhub_api`, kèm bốn header:

| Header | Ý nghĩa |
|---|---|
| `Host` | tên miền khách gõ |
| `X-Real-IP` | IP của khách |
| `X-Forwarded-For` | chuỗi IP khách và các proxy đã đi qua |
| `X-Forwarded-Proto` | giao thức gốc (`http`/`https`) |

API gọi `app.UseForwardedHeaders()` (đặt `KnownIPNetworks`/`KnownProxies` rỗng vì Nginx có IP động trong mạng Docker). Kiểm tra:

```text
$ curl -s localhost:8080/api/v1/whoami
{"instance":"api1","remoteIp":"192.168.155.1","scheme":"http"}
```

Không bật `UseForwardedHeaders` thì `remoteIp` là IP container Nginx (`192.168.155.7`). Khách tự gửi `X-Forwarded-For: 203.0.113.7` cũng không giả được IP: Nginx nối IP thật vào cuối và API chỉ tin một bước (`ForwardLimit = 1`).

## 2.2 Load balancing

```text
$ for i in 1 2 3 4; do curl -s -D - -o /dev/null localhost:8080/api/v1/courses/1/registrations | grep -i x-instance; done
X-Instance: api1
X-Instance: api2
X-Instance: api1
X-Instance: api2
```

Thuật toán mặc định là round robin. `max_fails=3 fail_timeout=30s`: bản nào lỗi 3 lần bị loại tạm 30 giây; `docker compose stop api2` thì mọi request rơi vào `api1`, không có lỗi 502.

**Vì sao API phải stateless.** Hai request liên tiếp của cùng một khách có thể rơi vào hai bản khác nhau. Nếu `api1` giữ giỏ hàng, phiên đăng nhập hay file upload trong RAM hoặc đĩa của nó thì `api2` không thấy, khách bị "mất" dữ liệu. Trạng thái phải nằm ở kho dùng chung: dữ liệu ở PostgreSQL, cache và phiên ở Redis, đăng nhập bằng JWT gửi kèm mỗi request. API của bài này không giữ trạng thái nào trong bộ nhớ nên chia tải được.

## 2.3 File tĩnh và IIS

`location /` trả `public/index.html` trực tiếp từ `/usr/share/nginx/html`, không đi qua API. Trang gọi `/api/...` cùng cổng nên không cần CORS.

**IIS** (Internet Information Services) là web server có sẵn trên Windows Server, quản lý bằng giao diện: Site, Binding, Application Pool. Dùng khi tổ chức đã chạy hạ tầng Windows, cần tích hợp Windows Authentication / Active Directory, hoặc quản trị viên quen IIS Manager. ASP.NET Core chạy trên IIS nhờ **ASP.NET Core Module (ANCM)**, cài cùng **Hosting Bundle**; `dotnet publish` sinh `web.config` khai báo handler `AspNetCoreModuleV2`. Chế độ `hostingModel="inprocess"` cho ứng dụng chạy ngay trong tiến trình `w3wp.exe` của Application Pool (nhanh nhất); `outofprocess` thì IIS làm reverse proxy cho Kestrel giống Nginx. Application Pool đặt **No Managed Code** vì ASP.NET Core không dùng CLR của .NET Framework. Trên Linux hoặc Docker thì dùng Nginx như bài này.
