-- Câu 1:
SELECT c.title FROM courses c
JOIN registrations r ON c.id = r.course_id
JOIN members m ON  r.member_id = m.id
WHERE m.full_name = 'Nguyễn An';

-- Câu 2:
SELECT c.id, c.title, COUNT(r.id) AS Total_members From courses c
LEFT JOIN registrations r ON c.id  = r.course_id
GROUP BY c.id, c.title
ORDER BY Total_members DESC;

-- Câu 3:
BEGIN;

INSERT INTO registrations (member_id, course_id)
VALUES
(
    (SELECT id FROM members WHERE full_name = 'Lê Chi'),
    (SELECT id FROM courses WHERE title = 'Cơ sở dữ liệu')
);

COMMIT;

-- Kiểm tra kết quả sau khi commit
SELECT m.full_name, c.title, r.registered_at
FROM registrations r
JOIN members m ON m.id = r.member_id
JOIN courses c ON c.id = r.course_id
WHERE m.full_name = 'Lê Chi';




SELECT * FROM members



