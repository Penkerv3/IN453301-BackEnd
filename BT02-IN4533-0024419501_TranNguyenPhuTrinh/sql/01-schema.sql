-- 1. Bảng thành viên (members)
CREATE TABLE members
(
	id        INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
	full_name VARCHAR(50) NOT NULL,
	email     VARCHAR(100) NOT NULL UNIQUE
);

-- 2. Bảng khoá học (courses)
CREATE TABLE courses
(
	id        INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
	title     VARCHAR(150) NOT NULL,
	capacity  INT NOT NULL CHECK (capacity > 0)
);

-- 3. Bảng phiếu đăng ký (registrations)
CREATE TABLE registrations
(
	id          INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
	member_id   INT NOT NULL,
	course_id   INT NOT NULL,
	status      VARCHAR(20) NOT NULL DEFAULT 'pending',
	created_at  TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

	CONSTRAINT fk_registrations_member 
	FOREIGN KEY (member_id) REFERENCES members(id) ON DELETE RESTRICT,
	CONSTRAINT fk_registrations_course 
	FOREIGN KEY (course_id) REFERENCES courses(id) ON DELETE RESTRICT,
	CONSTRAINT uq_member_course
	UNIQUE (member_id, course_id),
	CONSTRAINT chk_registration_status 
	CHECK (status IN ('confirmed', 'pending', 'cancelled'))
);