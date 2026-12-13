-- sql/01-schema.sql (starter)
CREATE TABLE members
(
  id        INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  full_name VARCHAR(100) NOT NULL,
  email     VARCHAR(150) NOT NULL UNIQUE
);

-- TODO(bt02-1.2): courses (id, title, capacity)
CREATE TABLE courses
(
  id       INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  title    VARCHAR(200) NOT NULL,
  capacity INT NOT NULL CHECK (capacity > 0)
);

-- TODO(bt02-1.2): registrations (id, member_id FK, course_id FK,
--                 status DEFAULT 'pending' + CHECK 3 values, UNIQUE (member_id, course_id))
CREATE TABLE registrations
(
  id        INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  member_id INT NOT NULL REFERENCES members (id),
  course_id INT NOT NULL REFERENCES courses (id),
  status    VARCHAR(20) NOT NULL DEFAULT 'pending'
            CHECK (status IN ('pending', 'confirmed', 'cancelled')),
  title VARCHAR(200) NOT NULL,
  UNIQUE (member_id, course_id)
);
