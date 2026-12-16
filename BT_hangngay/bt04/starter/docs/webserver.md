# Phần 2 — Web server

## 2.1 Reverse proxy

<!-- TODO(bt04-2.1): dán kết quả curl http://localhost:8080/api/v1/whoami, giải thích remoteIp -->

```text
$ curl -s localhost:8080/api/v1/whoami
{"instance":"api1","remoteIp":"192.168.155.1","scheme":"http"}
```

Nginx chuyển `/api/` sang nhóm `eduhub_api` và gửi kèm `Host`, `X-Real-IP`, `X-Forwarded-For`, `X-Forwarded-Proto`. API gọi `app.UseForwardedHeaders()` nên `remoteIp` là IP thật của khách (lấy từ `X-Forwarded-For`). Nếu không bật `UseForwardedHeaders` thì `remoteIp` là IP của container Nginx (ví dụ `192.168.155.7`).

## 2.2 Load balancing

<!-- TODO(bt04-2.2): dán kết quả vòng lặp curl thấy X-Instance đổi giữa api1 và api2 -->

```text
$ for i in 1 2 3 4; do curl -s -D - -o /dev/null localhost:8080/api/v1/courses/1/registrations | grep -i x-instance; done
X-Instance: api1
X-Instance: api2
X-Instance: api1
X-Instance: api2
```

Vì sao API phải stateless thì mới chia tải được?

Hai request liên tiếp của cùng một khách có thể rơi vào hai bản khác nhau (round robin). Nếu `api1` giữ phiên đăng nhập, giỏ hàng hay file upload trong RAM hoặc đĩa của nó thì `api2` không thấy, khách bị "mất" dữ liệu. Trạng thái phải nằm ở kho dùng chung: dữ liệu ở PostgreSQL, cache/phiên ở Redis, đăng nhập bằng JWT gửi kèm mỗi request. API của bài này không giữ trạng thái trong bộ nhớ nên chia tải được.

## 2.3 File tĩnh và IIS

<!-- TODO(bt04-2.3): trả lời ngắn (5–8 câu): IIS là gì, khi nào chọn IIS thay vì Nginx,
     ASP.NET Core Module (ANCM) và Hosting Bundle làm gì, in-process khác out-of-process ra sao -->

**IIS** (Internet Information Services) là web server có sẵn trên Windows Server, quản lý bằng giao diện (Site, Binding, Application Pool). Chọn IIS thay vì Nginx khi tổ chức đã chạy hạ tầng Windows, cần Windows Authentication / Active Directory, hoặc quản trị viên quen IIS Manager. ASP.NET Core chạy trên IIS nhờ **ASP.NET Core Module (ANCM)**, được cài cùng **Hosting Bundle** (gồm .NET runtime + ANCM); `dotnet publish` sinh `web.config` khai báo handler `AspNetCoreModuleV2`. Chế độ **in-process** cho ứng dụng chạy ngay trong tiến trình `w3wp.exe` của Application Pool (nhanh nhất). Chế độ **out-of-process** thì IIS làm reverse proxy chuyển request sang Kestrel chạy riêng, giống Nginx trong bài này.
