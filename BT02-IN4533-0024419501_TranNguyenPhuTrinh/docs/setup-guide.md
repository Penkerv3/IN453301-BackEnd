# HƯỚNG DẪN CÀI ĐẶT VÀ THIẾT LẬP POSTGRESQL CỤC BỘ (MỤC 1.1)

Tài liệu ghi lại toàn bộ quy trình thiết lập môi trường cơ sở dữ liệu trên máy tính cá nhân phục vụ Bài tập 02.

--------------------------------------------------------------------------------

1. CHUẨN BỊ VÀ TẢI BỘ CÀI ĐẶT

    - Phiên bản lựa chọn: PostgreSQL 18 dành cho hệ điều hành Windows (kiến trúc 64-bit).
    - Nguồn tải: Trang chủ chính thức postgresql.org (gói cài đặt của EnterpriseDB).
    - Mục đích: Cài đặt dịch vụ cơ sở dữ liệu chạy trực tiếp trên máy cục bộ (Localhost) để kiểm soát tài nguyên, không phụ thuộc kết nối Internet.

--------------------------------------------------------------------------------

2. QUY TRÌNH THIẾT LẬP VÀ CẤU HÌNH TRÊN MÁY TÍNH

    a. Lựa chọn thư mục và ổ đĩa cài đặt:
        - Trong giao diện Installation Directory, không sử dụng đường dẫn mặc định tại ổ đĩa hệ điều hành C:\Program Files.
        - Điều chỉnh đường dẫn cài đặt sang ổ đĩa H để quản lý dữ liệu tập trung:
            H:\My_App\postgresql
        - Thư mục chứa dữ liệu (Data Directory) được đặt tương ứng tại:
            H:\My_App\postgresql\data

    b. Lựa chọn các thành phần cài đặt (Select Components):
        - Tích chọn đầy đủ 4 thành phần mặc định:
            + PostgreSQL Server: Lõi máy chủ xử lý dữ liệu.
            + pgAdmin 4: Giao diện đồ họa phục vụ quản trị và thực thi truy vấn.
            + Stack Builder: Công cụ cập nhật trình điều khiển mở rộng.
            + Command Line Tools: Bộ tiện ích dòng lệnh (psql, pg_dump, pg_restore).

    c. Thiết lập tài khoản và mật khẩu quản trị:
        - Tên tài khoản siêu quản trị mặc định: postgres
        - Thiết lập mật khẩu đăng nhập quản trị và lưu trữ an toàn trên máy cá nhân.

    d. Thiết lập cổng mạng kết nối (Port):
        - Cổng mặc định của PostgreSQL: 5432
        - Xác nhận không có phần mềm khác chiếm dụng cổng 5432 trên máy.

    e. Hoàn tất cài đặt và kiểm tra dịch vụ Windows:
        - Sau khi tiến trình cài đặt hoàn thành, hệ điều hành tự động tạo dịch vụ nền mang tên:
            postgresql-x64-18
        - Dịch vụ được cấu hình khởi động tự động (Automatic) và ở trạng thái hoạt động (Running).

--------------------------------------------------------------------------------

3. KẾT NỐI VÀ KHỞI TẠO CƠ SỞ DỮ LIỆU BẰNG PGADMIN 4

    a. Đăng ký kết nối máy chủ trên pgAdmin 4:
        - Khởi động công cụ pgAdmin 4 từ menu Start.
        - Tạo một kết nối máy chủ mới (Register Server) với các thông số:
            + General -> Name: Tuine (tên định danh hiển thị trên cây thư mục).
            + Connection -> Host name/address: localhost
            + Connection -> Port: 5432
            + Connection -> Maintenance database: postgres
            + Connection -> Username: postgres
            + Connection -> Password: Nhập mật khẩu đã đặt ở bước cài đặt.
        - Nhấn Save để hoàn tất lưu trữ kết nối.

    b. Khởi tạo cơ sở dữ liệu eduhub_db:
        - Trên cây điều hướng Object Explorer, mở rộng máy chủ Tuine.
        - Nhấp chuột phải vào nhánh Databases, chọn Create -> Database...
        - Tại ô Database name, nhập chính xác tên: eduhub_db
        - Nhấn Save để tạo mới cơ sở dữ liệu.

--------------------------------------------------------------------------------

4. MINH CHỨNG KẾT NỐI THÀNH CÔNG

    - Chụp ảnh toàn bộ giao diện pgAdmin 4 hiển thị cây đối tượng gồm máy chủ Tuine, nhánh Databases đang chọn CSDL eduhub_db và thanh trạng thái hiển thị đường dẫn kết nối.
    - Tệp hình ảnh minh chứng được lưu trữ tại:
        docs/images/01-db-connect.png
