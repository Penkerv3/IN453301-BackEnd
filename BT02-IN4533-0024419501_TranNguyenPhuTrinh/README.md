# BÁO CÁO BÀI TẬP 02: EDUHUB MINI — CƠ SỞ DỮ LIỆU POSTGRESQL VÀ REST API

* Sinh viên thực hiện: Trần Nguyễn Phú Trình
* Mã số sinh viên: 0024419501
* Học phần: Lập trình Back End (Mã học phần: IN4533)
* Giảng viên phụ trách: ThS. Nguyễn Tuấn Kiệt
* Học kỳ 1 — Năm học: 2026 – 2027

--------------------------------------------------------------------------------

1. CÀI ĐẶT VÀ KẾT NỐI CƠ SỞ DỮ LIỆU (MỤC 1.1)

    a. Thông tin cài đặt trên máy cá nhân:
        - Hệ quản trị cơ sở dữ liệu: PostgreSQL phiên bản 18 (64-bit trên Windows).
        - Phương án thực hiện: Cài đặt và vận hành trực tiếp trên máy cục bộ (Localhost).
        - Thư mục cài đặt: H:\My_App\postgresql
        - Cổng kết nối dịch vụ mặc định: 5432
        - Dịch vụ chạy nền Windows Service: postgresql-x64-18.
        - Cơ sở dữ liệu bài làm: eduhub_db

    b. Minh chứng kết nối cơ sở dữ liệu:
        - Ảnh chụp màn hình pgAdmin 4 kết nối thành công vào CSDL eduhub_db được lưu tại:
          docs/images/db-connect.png

--------------------------------------------------------------------------------

2. HƯỚNG DẪN CHẠY CÁC KỊCH BẢN SQL (PHẦN 1)

    Các tệp SQL được thực thi trực tiếp trên CSDL eduhub_db theo thứ tự phụ thuộc:

    a. Tệp sql/01-schema.sql:
        - Tạo 3 bảng quan hệ gồm: members, courses và registrations.
        - Khóa chính tự tăng sử dụng cú pháp chuẩn INT GENERATED ALWAYS AS IDENTITY.
        - Ràng buộc duy nhất phức hợp: UNIQUE (member_id, course_id) nhằm đảm bảo mỗi thành viên chỉ được đăng ký một khóa học một lần.
        - Ràng buộc kiểm tra trạng thái: CHECK (status IN ('pending', 'confirmed', 'cancelled')) đi kèm giá trị mặc định DEFAULT 'pending'.
        - Thiết lập các khóa ngoại tham chiếu từ bảng registrations sang bảng members và courses.

    b. Tệp sql/02-seed.sql:
        - Nạp dữ liệu mẫu gồm 4 thành viên, 3 khóa học và 6 phiếu đăng ký.
        - Dữ liệu bao quát đủ cả 3 trạng thái: confirmed, pending, cancelled.
        - Thành viên số 4 (Nguyễn Văn D) không đăng ký khóa học nào để phục vụ kiểm thử truy vấn.

    c. Tệp sql/03-queries.sql:
        - Truy vấn (a): Trích xuất họ tên và tên khóa học của các phiếu có trạng thái confirmed, sắp xếp tăng dần theo họ tên thành viên.
        - Truy vấn (b): Đếm số phiếu đăng ký của từng khóa học, sử dụng phép nối LEFT JOIN kết hợp hàm COUNT(r.id) để những khóa chưa có người đăng ký vẫn hiển thị số lượng bằng 0.
        - Truy vấn (c): Sử dụng kỹ thuật Anti-join (LEFT JOIN kết hợp điều kiện WHERE r.id IS NULL) để lọc ra các thành viên chưa từng đăng ký khóa học nào.

--------------------------------------------------------------------------------

3. THIẾT KẾ REST API (PHẦN 2)

    Nội dung thiết kế được trình bày chi tiết trong tệp docs/api.md gồm:
    - Bảng đặc tả 4 endpoint cho tài nguyên registrations (xem danh sách, tạo đăng ký, xác nhận phiếu, hủy phiếu).
    - Toàn bộ đường dẫn URI đều tuân thủ nguyên tắc sử dụng danh từ số nhiều, không chứa động từ hành động.
    - Mẫu JSON Request và Response cho chức năng tạo đăng ký gồm:
        + Phản hồi thành công: Mã trạng thái HTTP 201 Created.
        + Phản hồi lỗi trùng đăng ký: Mã trạng thái HTTP 409 Conflict định dạng Problem Details (RFC 9457) với đầy đủ các trường type, title, status, detail, instance.

--------------------------------------------------------------------------------

4. KIỂM THỬ VÀ CÀI ĐẶT MINIMAL API (PHẦN 3)

    a. Danh sách lệnh kiểm thử cURL:
        - Tập hợp các lệnh curl có kèm cờ in header -i và mã trạng thái kỳ vọng được lưu tại:
          docs/requests.md

    b. Mã nguồn ứng dụng Minimal API:
        - Dự án được xây dựng bằng ASP.NET Core Minimal API kết nối PostgreSQL Local thông qua thư viện Npgsql.
        - Sử dụng câu lệnh truy vấn có tham số (@cId, @mId) nhằm ngăn ngừa triệt để lỗ hổng SQL Injection.
        - Bắt ngoại lệ PostgresException với mã lỗi SqlState 23505 (unique_violation) để trả về phản hồi lỗi 409 Conflict chuẩn RFC 9457.
        - Mã nguồn được đặt trong thư mục: src/Program.cs

    c. Cách khởi chạy ứng dụng:
        - Mở cửa sổ dòng lệnh tại thư mục src và chạy các lệnh:
            cd src
            dotnet run
        - Ứng dụng sẽ biên dịch và lắng nghe tại địa chỉ:
            http://localhost:5000

    d. Kiểm thử bằng cURL:
        - Mở một cửa sổ dòng lệnh khác và thực thi lệnh kiểm tra:
            curl.exe -i http://localhost:5000/api/v1/courses/2/registrations

    e. Minh chứng kết quả kiểm thử:
        - Ảnh chụp màn hình cửa sổ dòng lệnh trả về mã trạng thái HTTP/1.1 200 OK cùng dữ liệu JSON được lưu tại:
          docs/images/api-test.png
