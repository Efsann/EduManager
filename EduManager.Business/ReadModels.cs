using EduManager.Entities;

namespace EduManager.Business;

public enum Module
{
    Students, Teachers, Classes, Subjects, Assignments, Grades, Attendance, Timetable, Books, Loans,
    Announcements, Accounts, Audit, Rankings, ClassStatistics, GradeStatistics, AttendanceStatistics, Exams, Homework, Events
}

public sealed record Filter(string Search = "", int? ClassId = null, int? SubjectId = null,
    int? StudentId = null, int? AssignmentId = null, DateOnly? From = null, DateOnly? To = null,
    bool? Active = null, bool Overdue = false, int? TeacherId = null, int? Day = null, int? BookId = null, Gender? Gender = null, AssessmentType? Assessment = null, string? Room = null,
    int? RecordId = null, string? Category = null, int? Term = null, int? Year = null);

public sealed record DataRow(int Id, params object?[] Values);
public sealed record TableData(string[] Headers, IReadOnlyList<DataRow> Rows);
public sealed record Choice(int Id, string Label);
public sealed record AssignmentChoice(int Id, int ClassId, int SubjectId, string Label);
public sealed record StudentChoice(int Id, int ClassId, string Label);
public sealed record Lookups(IReadOnlyList<Choice> Classes, IReadOnlyList<Choice> Subjects,
    IReadOnlyList<Choice> Teachers, IReadOnlyList<StudentChoice> Students,
    IReadOnlyList<AssignmentChoice> Assignments, IReadOnlyList<Choice> Books, IReadOnlyList<string> Categories);

public sealed record CalendarItem(Module Module, int Id, string Title, DateOnly Start, DateOnly End, string? Detail = null)
{
    public string Key => $"{Module}/{Id}/{Start.DayNumber}";
}
public sealed record Notification(CalendarItem Item, bool Read);
public sealed record SearchHit(Module Module, int Id, string Label);
public sealed record ResultEntry(int StudentId, string Name, int? Points, bool Done, string? Notes);
public sealed record SchoolInfo(string Name, SchoolProfile Profile);
public sealed record ChartPoint(string Label, double Value);
public sealed record Dashboard(string SchoolName, int Students, int Teachers, int Classes, int Subjects,
    AttendanceSummary Today, double? AverageGrade, IReadOnlyList<ChartPoint> WeeklyAttendance,
    IReadOnlyList<ChartPoint> GradeDistribution, IReadOnlyList<string> RecentStudents,
    IReadOnlyList<ChartPoint> Rankings, IReadOnlyList<Announcement> Announcements, IReadOnlyList<string> Overdue);
