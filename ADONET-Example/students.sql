-- Tabela Course
CREATE TABLE Course (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL
);

-- Tabela Student
CREATE TABLE Student (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    Pesel CHAR(11) NOT NULL UNIQUE,
    Phone NVARCHAR(9) NULL,
    Email NVARCHAR(100) NULL
);

-- Tabela łącząca
CREATE TABLE StudentCourse (
    StudentId INT NOT NULL,
    CourseId INT NOT NULL,
    Grade DECIMAL(2,1) NULL,

    CONSTRAINT PK_StudentCourse PRIMARY KEY (StudentId, CourseId),

    CONSTRAINT FK_StudentCourse_Student
        FOREIGN KEY (StudentId) REFERENCES Student(Id)
        ON DELETE CASCADE,

    CONSTRAINT FK_StudentCourse_Course
        FOREIGN KEY (CourseId) REFERENCES Course(Id)
        ON DELETE CASCADE
);

-- Kursy
INSERT INTO Course (Name) VALUES
('Matematyka'),
('Fizyka'),
('Informatyka'),
('Bazy danych'),
('Algorytmy');

-- Studenci
INSERT INTO Student (FirstName, LastName, Pesel, Phone, Email) VALUES
('Jan', 'Kowalski', '12345678901', '123456789', 'jan.kowalski@example.com'),
('Anna', 'Nowak', '23456789012', NULL, 'anna.nowak@example.com'),
('Piotr', 'Zieliński', '34567890123', '987654321', NULL),
('Katarzyna', 'Wiśniewska', '45678901234', NULL, 'k.wisniewska@example.com'),
('Tomasz', 'Lewandowski', '56789012345', '555666777', 't.lewandowski@example.com'),
('Mariusz', 'Lewandowski', '56789012346', NULL, NULL);

-- Relacje Student-Kurs + oceny
INSERT INTO StudentCourse (StudentId, CourseId, Grade) VALUES
(1, 1, 4.5),  -- Jan - Matematyka
(1, 2, 3.5),  -- Jan - Fizyka
(1, 4, NULL), -- Jan - Bazy danych (brak oceny)

(2, 3, 5.0),  -- Anna - Informatyka
(2, 4, 4.0),  -- Anna - Bazy danych

(3, 1, 3.0),  -- Piotr - Matematyka

(4, 2, NULL), -- Katarzyna - Fizyka
(4, 5, 4.5),  -- Katarzyna - Algorytmy

(5, 3, 4.0),  -- Tomasz - Informatyka
(5, 5, 3.5);  -- Tomasz - Algorytmy
