-- Read-only queries for a SchoolDB demonstration database.
USE [SchoolDB];
GO

-- Active enrollment, capacity and available seats by class.
SELECT c.Name, c.AcademicYear, c.Capacity,
       COUNT(s.Id) AS ActiveStudents, c.Capacity - COUNT(s.Id) AS AvailableSeats
FROM dbo.Classes AS c
LEFT JOIN dbo.Students AS s ON s.ClassId = c.Id AND s.Active = 1
GROUP BY c.Id, c.Name, c.AcademicYear, c.Capacity
ORDER BY c.AcademicYear DESC, c.Name;

-- Grade statistics for existing assessments.
SELECT c.Name AS ClassName, f.Name AS Subject,
       COUNT_BIG(*) AS Assessments, AVG(CONVERT(decimal(6, 2), g.Score)) AS AverageScore,
       MIN(g.Score) AS MinimumScore, MAX(g.Score) AS MaximumScore
FROM dbo.Grades AS g
JOIN dbo.TeachingAssignments AS a ON a.Id = g.AssignmentId
JOIN dbo.Classes AS c ON c.Id = a.ClassId
JOIN dbo.Subjects AS f ON f.Id = a.SubjectId
GROUP BY c.Id, c.Name, f.Id, f.Name
ORDER BY c.Name, f.Name;

-- Present and late count as participation. Null rate means no records.
SELECT s.Id, s.FirstName, s.LastName, COUNT(a.Id) AS RecordedSessions,
       100.0 * COUNT(CASE WHEN a.Status IN (0, 2) THEN 1 END) / NULLIF(COUNT(a.Id), 0) AS AttendancePercent
FROM dbo.Students AS s
LEFT JOIN dbo.Attendance AS a ON a.StudentId = s.Id
GROUP BY s.Id, s.FirstName, s.LastName
ORDER BY s.LastName, s.FirstName;

-- Weekly timetable with lesson start/end times.
SELECT t.Day, CONVERT(time(0), DATEADD(minute, t.StartMinute, CAST('00:00' AS time))) AS StartTime,
       CONVERT(time(0), DATEADD(minute, t.StartMinute + t.Duration, CAST('00:00' AS datetime))) AS EndTime,
       t.Classroom, c.Name AS ClassName, f.Name AS Subject, p.FirstName, p.LastName
FROM dbo.Timetable AS t
JOIN dbo.TeachingAssignments AS a ON a.Id = t.AssignmentId
JOIN dbo.Classes AS c ON c.Id = a.ClassId
JOIN dbo.Subjects AS f ON f.Id = a.SubjectId
JOIN dbo.Teachers AS p ON p.Id = a.TeacherId
ORDER BY t.Day, t.StartMinute, c.Name;

-- Active overdue loans and catalog inventory.
SELECT b.Title, b.TotalCopies, b.AvailableCopies, l.BorrowedOn, l.DueOn,
       DATEDIFF(day, l.DueOn, CONVERT(date, GETDATE())) AS DaysOverdue
FROM dbo.BookLoans AS l
JOIN dbo.Books AS b ON b.Id = l.BookId
WHERE l.ReturnedOn IS NULL AND l.DueOn < CONVERT(date, GETDATE())
ORDER BY l.DueOn, b.Title;

