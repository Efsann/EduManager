namespace EduManager.Entities;

public enum WorkKind { Exam, Homework }
public enum EventCategory { SchoolEvent, Meeting, Examination, Holiday, AcademicActivity }
public enum GradeBand { NeedsImprovement, Satisfactory, Good, Excellent }
public enum WorkState { Planned, Completed, Cancelled, Pending }

public sealed class Coursework : Record
{
    public WorkKind Kind { get; set; }
    public int AssignmentId { get; set; }
    public TeachingAssignment Assignment { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateOnly Date { get; set; }
    public int StartMinute { get; set; }
    public int Duration { get; set; }
    public string Classroom { get; set; } = "";
    public int Maximum { get; set; } = 100;
    public bool Cancelled { get; set; }
    public string? FileName { get; set; }
    public byte[]? Document { get; set; }
    public List<Grade> Results { get; set; } = [];
    public List<Completion> Completions { get; set; } = [];
}

public sealed class Completion : Record
{
    public int CourseworkId { get; set; }
    public Coursework Coursework { get; set; } = null!;
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public DateOnly Date { get; set; }
}

public sealed class SchoolEvent : Record
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public EventCategory Category { get; set; }
    public Audience Audience { get; set; }
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
}

public sealed class ReadReceipt : Record
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string Key { get; set; } = "";
    public DateTime ReadUtc { get; set; }
}

public sealed class SchoolProfile : Record
{
    public string Address { get; set; } = "";
    public string Contact { get; set; } = "";
    public string ReportHeader { get; set; } = "";
    public int Year { get; set; }
    public int Term { get; set; } = 1;
    public string Language { get; set; } = "az";
    public bool Dark { get; set; }
    public byte[]? Logo { get; set; }
    public int Satisfactory { get; set; } = 51;
    public int Good { get; set; } = 71;
    public int Excellent { get; set; } = 91;

    public GradeBand Band(int score) => score >= Excellent ? GradeBand.Excellent :
        score >= Good ? GradeBand.Good : score >= Satisfactory ? GradeBand.Satisfactory : GradeBand.NeedsImprovement;
}
