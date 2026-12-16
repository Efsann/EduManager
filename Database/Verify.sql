-- Only read the database selected in SSMS, or via sqlcmd -d.
SET NOCOUNT ON;
IF OBJECT_ID(N'dbo.__EFMigrationsHistory') IS NULL
    THROW 51002, 'Select an initialized EduManager database.', 1;
SELECT DB_NAME() AS DatabaseName, COUNT(*) AS MigrationCount FROM dbo.__EFMigrationsHistory;
SELECT (SELECT COUNT(*) FROM dbo.Students) AS Students,
       (SELECT COUNT(*) FROM dbo.Teachers) AS Teachers,
       (SELECT COUNT(*) FROM dbo.Classes) AS Classes,
       (SELECT COUNT(*) FROM dbo.Grades) AS Grades,
       (SELECT COUNT(*) FROM dbo.Attendance) AS AttendanceEntries,
       (SELECT COUNT(*) FROM dbo.Timetable) AS Lessons,
       (SELECT COUNT(*) FROM dbo.Coursework) AS AssignmentsAndExams,
       (SELECT COUNT(*) FROM dbo.Books) AS Books,
       (SELECT COUNT(*) FROM dbo.Users) AS Accounts;
GO
