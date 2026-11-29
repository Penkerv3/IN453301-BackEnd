-- (a) Họ tên thành viên và tên khoá học của các phiếu confirmed, sắp xếp theo họ tên
SELECT 
    m.full_name AS ho_ten_thanh_vien,
    c.title     AS ten_khoa_hoc,
    r.status    AS trang_thai

FROM registrations r
INNER JOIN members m ON r.member_id = m.id
INNER JOIN courses c ON r.course_id = c.id
WHERE r.status = 'confirmed'
ORDER BY m.full_name ASC, c.title ASC;

-- (b) Số phiếu đăng ký của từng khoá học, kể cả khoá chưa có phiếu nào
SELECT 
    c.id        AS course_id,
    c.title     AS ten_khoa_hoc,
    COUNT(r.id) AS so_dang_ky

FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title
ORDER BY c.id ASC;

-- (c) Các thành viên chưa đăng ký khoá nào
SELECT
    m.id        AS member_id,
    m.full_name AS ho_ten_thanh_vien,
    m.email     AS email

FROM members m
LEFT JOIN registrations r ON m.id = r.member_id
WHERE r.id IS NULL
ORDER BY m.id ASC;