using EduManager.DataAccess;
using EduManager.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduManager.Business;

public sealed partial class SchoolService
{
    private async Task<TableData> WorkRows(ISchoolWork work, User actor, Module module, Filter f, string search)
    {
        var kind = module == Module.Exams ? WorkKind.Exam : WorkKind.Homework;
        var personal = actor.Role == Role.Student;
        var student = personal ? actor.StudentId : f.StudentId;
        var today = Today;
        var data = await TasksFor(work, actor).Where(x => x.Kind == kind &&
            (f.Active == null || x.Cancelled != f.Active) && (f.ClassId == null || x.Assignment.ClassId == f.ClassId) &&
            (student == null || x.Assignment.Class.Students.Any(s => s.Id == student) || x.Results.Any(r => r.StudentId == student)) &&
            (f.SubjectId == null || x.Assignment.SubjectId == f.SubjectId) && (f.TeacherId == null || x.Assignment.TeacherId == f.TeacherId) &&
            (f.From == null || x.Date >= f.From) && (f.To == null || x.Date <= f.To) &&
            (x.Title + " " + x.Assignment.Subject.Name + " " + x.Assignment.Class.Name).Contains(search))
            .OrderBy(x => x.Date).ThenBy(x => x.StartMinute)
            .Select(x => new { x.Id, x.Title, x.Date, x.Maximum, x.Cancelled, x.StartMinute, x.Duration, x.Classroom,
                Subject = x.Assignment.Subject.Name, Class = x.Assignment.Class.Name,
                Teacher = x.Assignment.Teacher.FirstName + " " + x.Assignment.Teacher.LastName,
                Completed = x.Completions.Count(c => student == null || c.StudentId == student),
                Count = x.Results.Count(g => student == null || g.StudentId == student),
                Average = x.Results.Where(g => student == null || g.StudentId == student).Average(g => (double?)g.RawScore) }).ToListAsync();
        var headers = new List<string> { "Title", "Subject", "Class", "Date", "Status", "Teacher", "Maximum", personal ? "Points" : "AveragePoints" };
        if (!personal) headers.Add("Results");
        if (kind == WorkKind.Exam) headers.AddRange(["Start", "Duration", "Classroom"]);
        else if (!personal) headers.Add("Completed");
        return new(headers.ToArray(), data.Select(x =>
        {
            var state = x.Cancelled ? WorkState.Cancelled : (personal && (x.Completed > 0 || x.Count > 0))
                ? WorkState.Completed : x.Date >= today ? WorkState.Planned : x.Count > 0 && !personal ? WorkState.Completed : WorkState.Pending;
            var row = new List<object?> { x.Title, x.Subject, x.Class, x.Date, state, x.Teacher, x.Maximum, x.Average };
            if (!personal) row.Add(x.Count);
            if (kind == WorkKind.Exam) row.AddRange([TimeOnly.MinValue.AddMinutes(x.StartMinute), x.Duration, x.Classroom]);
            else if (!personal) row.Add(x.Completed);
            return new DataRow(x.Id, row.ToArray());
        }).ToArray());
    }

    private static async Task<TableData> EventRows(ISchoolWork work, User actor, Filter f, string search)
    {
        var rows = await EventsFor(work, actor).Where(x => (x.Title + " " + x.Description).Contains(search) &&
            (f.From == null || x.End >= f.From) && (f.To == null || x.Start <= f.To)).OrderBy(x => x.Start).ToListAsync();
        return new(["Title", "EventCategory", "From", "To", "Audience", "Description"],
            rows.Select(x => new DataRow(x.Id, x.Title, x.Category, x.Start, x.End, x.Audience, x.Description)).ToArray());
    }

    public Task<List<CalendarItem>> CalendarAsync(DateOnly from, DateOnly to) =>
        ReadAsync((work, actor) => Calendar(work, actor, from, to, false));

    private async Task<List<CalendarItem>> Calendar(ISchoolWork work, User actor, DateOnly from, DateOnly to, bool alerts)
    {
        var items = new List<CalendarItem>();
        items.AddRange(await EventsFor(work, actor).Where(x => x.Start <= to && x.End >= from)
            .Select(x => new CalendarItem(Module.Events, x.Id, x.Title, x.Start, x.End, null)).ToListAsync());
        items.AddRange(await TasksFor(work, actor).Where(x => !x.Cancelled && x.Date >= from && x.Date <= to)
            .Select(x => new CalendarItem(x.Kind == WorkKind.Exam ? Module.Exams : Module.Homework, x.Id, x.Title, x.Date, x.Date,
                x.Assignment.Class.Name + " · " + x.Assignment.Subject.Name)).ToListAsync());
        items.AddRange(await VisibleAnnouncements(work, actor).Where(x => (alerts || x.PublishedOn >= from) && x.PublishedOn <= to)
            .Select(x => new CalendarItem(Module.Announcements, x.Id, x.Title, x.PublishedOn, x.PublishedOn, null)).ToListAsync());
        if (actor.Role != Role.Teacher)
        {
            var today = Today;
            items.AddRange(await work.Set<BookLoan>().Read().Where(x => (actor.Role == Role.Administrator || x.StudentId == actor.StudentId)
                && x.ReturnedOn == null && (alerts ? x.DueOn < today : x.DueOn >= from && x.DueOn <= to))
                .Select(x => new CalendarItem(Module.Loans, x.Id, x.Book.Title, x.DueOn, x.DueOn, null)).ToListAsync());
        }
        return items.OrderBy(x => x.Start).ThenBy(x => x.Title).ToList();
    }

    public Task<List<Notification>> NotificationsAsync() => ReadAsync(async (work, actor) =>
    {
        var items = await Calendar(work, actor, Today, Today.AddDays(7), true);
        var read = (await work.Set<ReadReceipt>().Read().Where(x => x.UserId == actor.Id).Select(x => x.Key).ToListAsync()).ToHashSet();
        return items.Select(x => new Notification(x, read.Contains(x.Key))).OrderBy(x => x.Read).ThenBy(x => x.Item.Start).ToList();
    });

    public Task MarkReadAsync(string? key = null) => WriteAsync("MarkedRead", "Notifications", async (work, actor) =>
    {
        var current = await Calendar(work, actor, Today, Today.AddDays(7), true);
        var read = (await work.Set<ReadReceipt>().Read().Where(x => x.UserId == actor.Id).Select(x => x.Key).ToListAsync()).ToHashSet();
        foreach (var item in current.Where(x => (key == null || x.Key == key) && !read.Contains(x.Key)))
            work.Set<ReadReceipt>().Add(new() { UserId = actor.Id, Key = item.Key, ReadUtc = UtcNow });
        return null;
    });

    public Task<List<SearchHit>> SearchAsync(string term, CancellationToken token = default) => ReadAsync(async (work, actor) =>
    {
        var hits = new List<SearchHit>();
        var text = term.Trim();
        if (text.Length == 0) return hits;
        if (actor.Role == Role.Administrator)
        {
            hits.AddRange(await work.Set<Student>().Read().Where(x => (x.FirstName + " " + x.LastName + " " + (x.RegistrationNumber ?? "")).Contains(text))
                .Select(x => new SearchHit(Module.Students, x.Id, x.FirstName + " " + x.LastName + " · " + x.Class.Name)).Take(12).ToListAsync(token));
            hits.AddRange(await work.Set<Teacher>().Read().Where(x => (x.FirstName + " " + x.LastName).Contains(text))
                .Select(x => new SearchHit(Module.Teachers, x.Id, x.FirstName + " " + x.LastName)).Take(12).ToListAsync(token));
            hits.AddRange(await work.Set<Book>().Read().Where(x => (x.Title + " " + x.Author + " " + x.Isbn).Contains(text))
                .Select(x => new SearchHit(Module.Books, x.Id, x.Title)).Take(12).ToListAsync(token));
        }
        if (actor.Role != Role.Student)
        {
            var assignments = VisibleAssignments(work, actor);
            hits.AddRange(await work.Set<SchoolClass>().Read().Where(x => x.Name.Contains(text) &&
                (actor.Role == Role.Administrator || assignments.Any(a => a.ClassId == x.Id)))
                .Select(x => new SearchHit(Module.Classes, x.Id, x.Name)).Take(12).ToListAsync(token));
            hits.AddRange(await work.Set<Subject>().Read().Where(x => x.Name.Contains(text) &&
                (actor.Role == Role.Administrator || assignments.Any(a => a.SubjectId == x.Id)))
                .Select(x => new SearchHit(Module.Subjects, x.Id, x.Name)).Take(12).ToListAsync(token));
        }
        var notices = actor.Role == Role.Administrator ? work.Set<Announcement>().Read() : VisibleAnnouncements(work, actor);
        hits.AddRange(await notices.Where(x => (x.Title + " " + x.Body).Contains(text))
            .Select(x => new SearchHit(Module.Announcements, x.Id, x.Title)).Take(12).ToListAsync(token));
        hits.AddRange(await EventsFor(work, actor).Where(x => (x.Title + " " + x.Description).Contains(text))
            .Select(x => new SearchHit(Module.Events, x.Id, x.Title)).Take(12).ToListAsync(token));
        hits.AddRange(await TasksFor(work, actor).Where(x => x.Title.Contains(text))
            .Select(x => new SearchHit(x.Kind == WorkKind.Exam ? Module.Exams : Module.Homework, x.Id, x.Title)).Take(12).ToListAsync(token));
        return hits;
    });

    public Task<Insights> InsightsAsync() => ReadAsync(async (work, actor) =>
    {
        var today = Today;
        var start = new DateOnly(today.Year, today.Month, 1).AddMonths(-5);
        var admin = actor.Role == Role.Administrator;
        var personal = actor.Role == Role.Student;
        var grades = Grades(work, actor, new(), "");
        var attendance = AttendanceQuery(work, actor, new(), "");
        var months = await attendance.Where(x => x.Date >= start && x.Date <= today)
            .GroupBy(x => new { x.Date.Year, x.Date.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Rate = g.Average(x => x.Status == AttendanceStatus.Late || x.Status == AttendanceStatus.Present ? 100.0 : 0.0) }).ToListAsync();
        var entries = admin ? await work.Set<Student>().Read().Where(x => x.EnrolledOn >= start)
            .GroupBy(x => new { x.EnrolledOn.Year, x.EnrolledOn.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() }).ToListAsync() : [];
        var range = Enumerable.Range(0, 6).Select(i => start.AddMonths(i)).ToArray();
        var byClass = personal ? [] : await grades.GroupBy(x => new { x.Assignment.ClassId, x.Assignment.Class.Name })
            .OrderBy(g => g.Key.Name).Select(g => new ChartPoint(g.Key.Name, g.Average(x => (double)x.Score))).ToListAsync();
        var bySubject = await grades.GroupBy(x => new { x.Assignment.SubjectId, x.Assignment.Subject.Name })
            .OrderBy(g => g.Key.Name).Select(g => new ChartPoint(g.Key.Name, g.Average(x => (double)x.Score))).ToListAsync();
        var risk = personal ? [] : await attendance.GroupBy(x => new { x.StudentId, x.Student.FirstName, x.Student.LastName })
            .Select(g => new { g.Key.FirstName, g.Key.LastName, Rate = g.Average(x => x.Status == AttendanceStatus.Late || x.Status == AttendanceStatus.Present ? 100.0 : 0.0) })
            .Where(x => x.Rate < 85).OrderBy(x => x.Rate).Take(6).ToListAsync();
        var loans = work.Set<BookLoan>().Read().Where(x => x.ReturnedOn == null && (admin || x.StudentId == actor.StudentId));
        var workItems = TasksFor(work, actor).Where(x => !x.Cancelled);
        var upcoming = await Calendar(work, actor, today, today.AddDays(30), false);
        var day = (int)today.DayOfWeek;
        var schedule = await TimetableRows(work, actor, new(Day: day), "");
        var recent = await grades.OrderByDescending(x => x.Date).Take(6)
            .Select(x => new ChartPoint(x.Assignment.Subject.Name, x.Score)).ToListAsync();
        var personalRate = await attendance.AverageAsync(x => x.Status == AttendanceStatus.Present || x.Status == AttendanceStatus.Late ? (double?)100 : 0);
        var lessons = work.Set<Lesson>().Read();
        var duties = VisibleAssignments(work, actor);
        var marks = work.Set<Attendance>().Read();
        var missing = await duties.CountAsync(x => lessons.Any(l => l.AssignmentId == x.Id && l.Day == day) &&
            !marks.Any(m => m.AssignmentId == x.Id && m.Date == today));
        var grading = personal ? 0 : await workItems.CountAsync(x => x.Date <= today &&
            x.Results.Count < x.Assignment.Class.Students.Count(s => s.Active && s.EnrolledOn <= x.Date));
        return new Insights(range.Select(d => new ChartPoint(d.ToString("MM.yy"), months.FirstOrDefault(m => m.Year == d.Year && m.Month == d.Month)?.Rate ?? double.NaN)).ToArray(),
            byClass, bySubject, range.Select(d => new ChartPoint(d.ToString("MM.yy"), entries.FirstOrDefault(m => m.Year == d.Year && m.Month == d.Month)?.Count ?? 0)).ToArray(),
            risk.Select(x => $"{x.FirstName} {x.LastName}  ·  {x.Rate:0.#}%").ToArray(), recent, upcoming, schedule,
            await workItems.CountAsync(x => x.Kind == WorkKind.Exam && x.Date >= today), await loans.CountAsync(),
            await loans.CountAsync(x => x.DueOn < today), await loans.Select(x => x.Book.Title).Take(6).ToListAsync(), personalRate, missing, grading);
    });
}

public sealed record Insights(IReadOnlyList<ChartPoint> Monthly, IReadOnlyList<ChartPoint> ByClass,
    IReadOnlyList<ChartPoint> BySubject, IReadOnlyList<ChartPoint> Enrollment, string[] Attention,
    IReadOnlyList<ChartPoint> RecentGrades, List<CalendarItem> Upcoming, TableData Schedule, int ExamCount,
    int LoanCount, int OverdueCount, List<string> Borrowed, double? Rate, int AttendanceTasks, int PendingGrades);
