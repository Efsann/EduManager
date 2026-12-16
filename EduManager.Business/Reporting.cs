using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using EduManager.DataAccess;
using EduManager.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduManager.Business;

public sealed partial class SchoolService
{
    public Task<GradeSummary> GetGradeSummaryAsync(Filter filter) => ReadAsync(async (work, actor) =>
    {
        var query = Grades(work, actor, filter, filter.Search.Trim());
        return await query.GroupBy(_ => 1).Select(g =>
            new GradeSummary(g.Count(), g.Average(x => (double)x.Score), g.Min(x => x.Score), g.Max(x => x.Score)))
            .SingleOrDefaultAsync() ?? new GradeSummary(0, null, null, null);
    });

    public Task<AttendanceSummary> GetAttendanceSummaryAsync(Filter filter) => ReadAsync(async (work, actor) =>
        AttendanceSummary.From(await AttendanceQuery(work, actor, filter, filter.Search.Trim()).Select(x => x.Status).ToListAsync()));

    public Task<Dashboard> GetDashboardAsync() => ReadAsync(async (work, actor) =>
    {
        var administrator = actor.Role == Role.Administrator;
        var assignments = VisibleAssignments(work, actor);
        var gradeQuery = Grades(work, actor, new(), "");
        var gradeScores = await gradeQuery.Select(x => x.Score).ToListAsync();
        var today = Today;
        var startDay = today.AddDays(-6);
        var attendance = await AttendanceQuery(work, actor, new(From: startDay, To: today), "")
            .Select(x => new { x.Date, x.Status }).ToListAsync();
        var attendanceByDate = attendance.ToLookup(x => x.Date, x => x.Status);
        var weekly = Enumerable.Range(0, 7).Select(i => startDay.AddDays(i))
            .Select(date => new ChartPoint(date.ToString("dd.MM", CultureInfo.InvariantCulture),
                AttendanceSummary.From(attendanceByDate[date]).Rate ?? double.NaN)).ToArray();
        var bands = await work.Set<SchoolProfile>().Read().Select(x => new { x.Satisfactory, x.Good, x.Excellent })
            .FirstOrDefaultAsync() ?? new { Satisfactory = 51, Good = 71, Excellent = 91 };
        var cutoffs = new[] { 0, bands.Satisfactory, bands.Good, bands.Excellent, 101 };
        var distribution = Enumerable.Range(0, 4).Select(i => new ChartPoint($"{cutoffs[i]}–{cutoffs[i + 1] - 1}",
            gradeScores.Count(score => score >= cutoffs[i] && score < cutoffs[i + 1]))).ToArray();
        var ranking = actor.Role == Role.Student ? [] : await Ranking(gradeQuery).Take(5).ToListAsync();
        var announcements = await VisibleAnnouncements(work, actor).OrderByDescending(x => x.Priority)
            .ThenByDescending(x => x.PublishedOn).Take(6).ToListAsync();
        var overdue = administrator ? await work.Set<BookLoan>().Read()
            .Where(x => x.ReturnedOn == null && x.DueOn < today).OrderBy(x => x.DueOn).Take(6)
            .Select(x => x.Book.Title + " · " + x.Student.FirstName + " " + x.Student.LastName).ToListAsync() : [];
        var recent = administrator ? await work.Set<Student>().Read().OrderByDescending(x => x.EnrolledOn)
            .ThenByDescending(x => x.Id).Take(6).Select(x => x.FirstName + " " + x.LastName + " · " + x.Class.Name).ToListAsync() : [];
        var attendanceToday = AttendanceSummary.From(attendanceByDate[today]);
        var name = await work.Set<ApplicationSetting>().Read().Where(x => x.Key == "SchoolName")
            .Select(x => x.Value).SingleOrDefaultAsync() ?? "EduManager";
        return new Dashboard(name,
            administrator ? await work.Set<Student>().Read().CountAsync(x => x.Active) : 0,
            administrator ? await work.Set<Teacher>().Read().CountAsync(x => x.Active) : 0,
            administrator ? await work.Set<SchoolClass>().Read().CountAsync() : await assignments.Select(x => x.ClassId).Distinct().CountAsync(),
            administrator ? await work.Set<Subject>().Read().CountAsync() : await assignments.Select(x => x.SubjectId).Distinct().CountAsync(),
            attendanceToday, gradeScores.Count == 0 ? null : gradeScores.Average(), weekly, distribution, recent,
            ranking.Select(x => new ChartPoint(x.Name, x.Average)).ToArray(), announcements, overdue);
    });

    private static IQueryable<RankedStudent> Ranking(IQueryable<Grade> grades) =>
        grades.GroupBy(x => new { x.StudentId, x.Student.FirstName, x.Student.LastName })
            .Select(g => new RankedStudent { Id = g.Key.StudentId, Name = g.Key.FirstName + " " + g.Key.LastName,
                Count = g.Count(), Average = g.Average(x => (double)x.Score) })
            .OrderByDescending(x => x.Average).ThenBy(x => x.Name).ThenBy(x => x.Id);

    private sealed class RankedStudent
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
        public int Count { get; init; }
        public double Average { get; init; }
    }

    private static async Task<TableData> StatisticsRows(ISchoolWork work, User actor, Module module, Filter f, string search)
    {
        Admin(actor);
        if (module == Module.ClassStatistics) return await ClassRows(work, actor, f, search);
        if (module == Module.Rankings)
        {
            var ranks = await Ranking(Grades(work, actor, f, search)).ToListAsync();
            return new(["Position", "Student", "Count", "Average"], ranks.Select((x, i) =>
                new DataRow(x.Id, i + 1, x.Name, x.Count, Math.Round(x.Average, 2))).ToArray());
        }
        if (module == Module.GradeStatistics)
        {
            var result = await Grades(work, actor, f, search).GroupBy(x => new { x.Assignment.ClassId, Class = x.Assignment.Class.Name,
                Subject = x.Assignment.Subject.Name })
                .Select(g => new { g.Key.ClassId, g.Key.Class, g.Key.Subject, Count = g.Count(),
                    Avg = g.Average(x => (double)x.Score), Min = g.Min(x => x.Score), Max = g.Max(x => x.Score) })
                .OrderBy(x => x.Class).ThenBy(x => x.Subject).ToListAsync();
            return new(["Class", "Subject", "Count", "Average", "Minimum", "Maximum"], result.Select(x =>
                new DataRow(x.ClassId, x.Class, x.Subject, x.Count, Math.Round(x.Avg, 2), x.Min, x.Max)).ToArray());
        }
        var attendance = await AttendanceQuery(work, actor, f, search)
            .GroupBy(x => new { x.Assignment.ClassId, Name = x.Assignment.Class.Name, x.Status })
            .Select(g => new { g.Key.ClassId, g.Key.Name, g.Key.Status, Count = g.Count() }).ToListAsync();
        return new(["Class", "Present", "Absent", "Late", "Excused", "AttendanceRate"],
            attendance.GroupBy(x => new { x.ClassId, x.Name }).OrderBy(g => g.Key.Name).Select(g =>
            {
                var counts = g.ToDictionary(x => x.Status, x => x.Count);
                var stats = new AttendanceSummary(counts.GetValueOrDefault(AttendanceStatus.Present),
                    counts.GetValueOrDefault(AttendanceStatus.Absent), counts.GetValueOrDefault(AttendanceStatus.Late),
                    counts.GetValueOrDefault(AttendanceStatus.Excused));
                return new DataRow(g.Key.ClassId, g.Key.Name, stats.Present, stats.Absent, stats.Late, stats.Excused,
                    stats.Rate is double rate ? Math.Round(rate, 2) : null);
            }).ToArray());
    }

    private static async Task<TableData> BookRows(ISchoolWork work, User actor, Filter f, string search)
    {
        Admin(actor);
        var data = await work.Set<Book>().Read().Where(x => (f.Active == null || x.Archived != f.Active) &&
            (f.Category == null || x.Category == f.Category) && (x.Title + " " + x.Author + " " + x.Isbn + " " + x.Category)
            .Contains(search)).OrderBy(x => x.Title).ToListAsync();
        return new(["BookTitle", "Author", "ISBN", "Category", "TotalCopies", "AvailableCopies", "PublicationYear", "Active"],
            data.Select(x => new DataRow(x.Id, x.Title, x.Author, x.Isbn, x.Category, x.TotalCopies, x.AvailableCopies, x.PublicationYear, !x.Archived)).ToArray());
    }

    private async Task<TableData> LoanRows(ISchoolWork work, User actor, Filter f, string search)
    {
        if (actor.Role == Role.Teacher) throw Denied();
        var today = Today;
        var data = await work.Set<BookLoan>().Read()
            .Where(x => (actor.Role == Role.Administrator || x.StudentId == actor.StudentId) &&
                (f.Active == null || (x.ReturnedOn == null) == f.Active) && (f.StudentId == null || x.StudentId == f.StudentId) && (f.ClassId == null || x.Student.ClassId == f.ClassId) &&
                (f.BookId == null || x.BookId == f.BookId) &&
                (!f.Overdue || (x.ReturnedOn == null && x.DueOn < today)) &&
                (f.From == null || x.BorrowedOn >= f.From) && (f.To == null || x.BorrowedOn <= f.To) &&
                (x.Book.Title + " " + x.Student.FirstName + " " + x.Student.LastName).Contains(search))
            .OrderByDescending(x => x.BorrowedOn)
            .Select(x => new { x.Id, Book = x.Book.Title, Student = x.Student.FirstName + " " + x.Student.LastName,
                x.BorrowedOn, x.DueOn, x.ReturnedOn }).ToListAsync();
        return new(["BookTitle", "Student", "BorrowedOn", "DueOn", "ReturnedOn", "Overdue"],
            data.Select(x => new DataRow(x.Id, x.Book, x.Student, x.BorrowedOn, x.DueOn, x.ReturnedOn, x.ReturnedOn == null && x.DueOn < today)).ToArray());
    }

    private IQueryable<Announcement> VisibleAnnouncements(ISchoolWork work, User actor)
    {
        var audience = actor.Role == Role.Teacher ? Audience.Teachers : actor.Role == Role.Student ? Audience.Students : Audience.Administrators;
        var today = Today;
        var schoolClass = actor.Student?.ClassId;
        var assignments = VisibleAssignments(work, actor);
        return work.Set<Announcement>().Read().Where(x => x.Active && x.PublishedOn <= today &&
            (x.ExpiresOn == null || x.ExpiresOn >= today) && (x.Audience == Audience.Everyone || x.Audience == audience) &&
            (x.ClassId == null || x.ClassId == schoolClass || assignments.Any(a => a.ClassId == x.ClassId)));
    }

    private async Task<TableData> AnnouncementRows(ISchoolWork work, User actor, Filter f, string search)
    {
        var query = actor.Role == Role.Administrator ? work.Set<Announcement>().Read() : VisibleAnnouncements(work, actor);
        var data = await query.Include(x => x.Author).Include(x => x.Class).Where(x => (f.Active == null || f.Active == x.Active) &&
            (f.From == null || x.PublishedOn >= f.From) && (f.To == null || x.PublishedOn <= f.To) &&
            (x.Title + " " + x.Body).Contains(search)).OrderByDescending(x => x.PublishedOn).ThenByDescending(x => x.Priority).ToListAsync();
        return new(["Title", "PublishedOn", "Audience", "Priority", "Active", "ExpiresOn", "Class", "Author", "Body"],
            data.Select(x => new DataRow(x.Id, x.Title, x.PublishedOn, x.Audience, x.Priority, x.Active, x.ExpiresOn, x.Class?.Name, x.Author?.Username, x.Body)).ToArray());
    }

    private static async Task<TableData> AccountRows(ISchoolWork work, User actor, Filter f, string search)
    {
        Admin(actor);
        var data = await Accounts(work).Where(x => (f.Active == null || f.Active == x.Active) && x.Username.Contains(search))
            .OrderBy(x => x.Username).Select(x => new { x.Id, x.Username, x.Role, x.Active, Person = x.Teacher != null
                ? x.Teacher.FirstName + " " + x.Teacher.LastName : x.Student != null ? x.Student.FirstName + " " + x.Student.LastName : "" })
            .ToListAsync();
        return new(["Username", "Role", "Person", "Active"], data.Select(x => new DataRow(x.Id, x.Username, x.Role, x.Person, x.Active)).ToArray());
    }

    private static async Task<TableData> AuditRows(ISchoolWork work, User actor, Filter f, string search)
    {
        Admin(actor);
        var from = f.From?.ToDateTime(TimeOnly.MinValue);
        var until = f.To?.ToDateTime(TimeOnly.MaxValue);
        var data = await work.Set<AuditLog>().Read().Where(x => (from == null || x.UtcTime >= from) &&
            (until == null || x.UtcTime <= until) && (x.User.Username + " " + x.Action + " " + x.Entity).Contains(search))
            .OrderByDescending(x => x.UtcTime).Take(2000)
            .Select(x => new { x.Id, x.UtcTime, x.User.Username, x.Action, x.Entity, x.TargetId }).ToListAsync();
        return new(["UtcTime", "Username", "Action", "Entity", "TargetId"], data.Select(x =>
            new DataRow(x.Id, x.UtcTime, x.Username, x.Action, x.Entity, x.TargetId)).ToArray());
    }
}

public static class ReportExport
{
    public static async Task CsvAsync(Stream destination, string[] headings, IEnumerable<object?[]> rows)
    {
        await using var writer = new StreamWriter(destination, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true);
        await writer.WriteLineAsync(string.Join(",", headings.Select(Escape)));
        foreach (var row in rows)
            await writer.WriteLineAsync(string.Join(",", row.Select(cell => Escape(Convert.ToString(cell, CultureInfo.InvariantCulture) ?? ""))));
    }

    public static void Excel(Stream destination, string[] headings, IEnumerable<object?[]> rows, string[]? metadata = null)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("EduManager");
        var start = (metadata?.Length ?? 0) + 1;
        for (int i = 0; i < start - 1; i++)
        {
            var lineHeader = sheet.Range(i + 1, 1, i + 1, headings.Length);
            lineHeader.Merge();
            lineHeader.Style.Fill.BackgroundColor = XLColor.FromHtml("#F0F2FA");
            lineHeader.Style.Font.FontColor = XLColor.FromHtml("#212D55");
            lineHeader.Style.Font.Bold = i < 2;
            lineHeader.Style.Font.FontSize = i == 0 ? 15 : 10;
            lineHeader.Style.Alignment.WrapText = true;
            sheet.Row(i + 1).Height = 30;
            sheet.Cell(i + 1, 1).Value = metadata![i];
        }
        for (var col = 0; col < headings.Length; col++)
            sheet.Cell(start, col + 1).Value = headings[col];
        var header = sheet.Range(start, 1, start, headings.Length);
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#212D55");
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        sheet.SheetView.FreezeRows(start);
        var line = start + 1;
        foreach (var row in rows)
        {
            for (var i = 0; i < row.Length; i++)
            {
                var cell = sheet.Cell(line, i + 1);
                switch (row[i])
                {
                    case int number: cell.Value = number; break;
                    case double number: cell.Value = number; break;
                    case DateOnly date: cell.Value = date.ToDateTime(TimeOnly.MinValue); cell.Style.DateFormat.Format = "dd.MM.yyyy"; break;
                    case DateTime date: cell.Value = date; cell.Style.DateFormat.Format = "dd.MM.yyyy HH:mm"; break;
                    default: cell.Value = Convert.ToString(row[i], CultureInfo.CurrentCulture) ?? ""; break;
                }
            }
            line++;
        }
        sheet.Columns(1, headings.Length).AdjustToContents(8, 42);
        if (line > start + 1) sheet.Range(start, 1, line - 1, headings.Length).SetAutoFilter();
        workbook.SaveAs(destination);
    }

    private static string Escape(string value)
    {
        var trimmed = value.TrimStart();
        if ((trimmed.Length > 0 && "=+-@".Contains(trimmed[0])) ||
            (value.Length > 0 && (value[0] is '\t' or '\r' or '\n')))
            value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
