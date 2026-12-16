namespace EduManager.Entities;

public enum Role { Administrator, Teacher, Student }
public enum Gender { Female, Male, Unspecified }
public enum AssessmentType { Quiz, Exam, Project, Classwork }
public enum AttendanceStatus { Present, Absent, Late, Excused }
public enum Audience { Everyone, Teachers, Students, Administrators }
public enum Priority { Normal, Important, Urgent }

public abstract class Record
{
    public int Id { get; set; }
}

public sealed class User : Record
{
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public Role Role { get; set; }
    public bool Active { get; set; } = true;
    public int? TeacherId { get; set; }
    public Teacher? Teacher { get; set; }
    public int? StudentId { get; set; }
    public Student? Student { get; set; }
    public int SecurityVersion { get; set; }
}

public abstract class Person : Record
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Phone { get; set; } = "";
    public bool Active { get; set; } = true;
    public string FullName => FirstName + " " + LastName;
}

public sealed class Student : Person
{
    public string? RegistrationNumber { get; set; }
    public string? Notes { get; set; }
    public DateOnly BirthDate { get; set; }
    public Gender Gender { get; set; }
    public string Guardian { get; set; } = "";
    public string GuardianPhone { get; set; } = "";
    public string Address { get; set; } = "";
    public int ClassId { get; set; }
    public SchoolClass Class { get; set; } = null!;
    public DateOnly EnrolledOn { get; set; }
    public byte[]? Photo { get; set; }
}

public sealed class Teacher : Person
{
    public string? Specialization { get; set; }
    public DateOnly? EmployedOn { get; set; }
    public string Email { get; set; } = "";
}

public sealed class SchoolClass : Record
{
    public string Name { get; set; } = "";
    public int AcademicYear { get; set; }
    public int Capacity { get; set; }
    public int? SupervisorId { get; set; }
    public Teacher? Supervisor { get; set; }
    public List<Student> Students { get; set; } = [];
    public List<TeachingAssignment> Assignments { get; set; } = [];
}

public sealed class Subject : Record
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

public sealed class TeachingAssignment : Record
{
    public int TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;
    public int ClassId { get; set; }
    public SchoolClass Class { get; set; } = null!;
    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
}

public sealed class Grade : Record
{
    public int AssignmentId { get; set; }
    public TeachingAssignment Assignment { get; set; } = null!;
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public DateOnly Date { get; set; }
    public AssessmentType Type { get; set; }
    public int Score { get; set; }
    public string? Title { get; set; }
    public string? Notes { get; set; }
    public int? CourseworkId { get; set; }
    public Coursework? Coursework { get; set; }
    public int? RawScore { get; set; }
}

public sealed class Attendance : Record
{
    public int AssignmentId { get; set; }
    public TeachingAssignment Assignment { get; set; } = null!;
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public DateOnly Date { get; set; }
    public string? Notes { get; set; }
    public AttendanceStatus Status { get; set; }
}

public sealed class Lesson : Record
{
    public int AssignmentId { get; set; }
    public TeachingAssignment Assignment { get; set; } = null!;
    public int Day { get; set; }
    public int StartMinute { get; set; }
    public int Duration { get; set; }
    public string Classroom { get; set; } = "";
}

public sealed class Book : Record
{
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Isbn { get; set; } = "";
    public string Category { get; set; } = "";
    public int? PublicationYear { get; set; }
    public bool Archived { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
}

public sealed class BookLoan : Record
{
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public DateOnly BorrowedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public DateOnly? ReturnedOn { get; set; }
}

public sealed class Announcement : Record
{
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public DateOnly? ExpiresOn { get; set; }
    public int? ClassId { get; set; }
    public SchoolClass? Class { get; set; }
    public int? AuthorId { get; set; }
    public User? Author { get; set; }
    public DateOnly PublishedOn { get; set; }
    public Audience Audience { get; set; }
    public Priority Priority { get; set; }
    public bool Active { get; set; } = true;
}

public sealed class AuditLog : Record
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public DateTime UtcTime { get; set; }
    public string Action { get; set; } = "";
    public string Entity { get; set; } = "";
    public int? TargetId { get; set; }
}

public sealed class ApplicationSetting : Record
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}
