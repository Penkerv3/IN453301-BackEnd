-- 1. Thêm 4 thành viên (Nguyễn Văn D sẽ chưa đăng ký khoá nào)
INSERT INTO members (full_name, email) VALUES
    ('Tran Nguyen Phu Trinh', 'tnpt@dthu.edu.vn'),
    ('Tran Thi Ngoc Nhu', 'ttnnb@dthu.edu.vn'),
    ('Thai Hong Hiep', 'thh@dthu.edu.vn'),
    ('Trinh Quang Duy', 'tqd@dthu.edu.vn');

-- 2. Thêm 3 khoá học (Khoá UI/UX chưa có ai đăng ký)
INSERT INTO courses (title, capacity) VALUES
    ('Lap trinh Front End', 40),
    ('OOP C#', 40),
    ('Lap trinh Back End', 40);

-- 3. Thêm 6 phiếu đăng ký (Đủ 3 trạng thái: confirmed, pending, cancelled)
INSERT INTO registrations (member_id, course_id, status) VALUES
    (1, 1, 'confirmed'),
    (2, 1, 'confirmed'),
    (3, 1, 'pending'),
    (1, 2, 'confirmed'),
    (2, 2, 'pending'),
    (3, 2, 'cancelled');