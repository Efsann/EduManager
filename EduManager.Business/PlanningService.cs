using EduManager.DataAccess;
using EduManager.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduManager.Business;

public sealed partial class SchoolService
{
    private static IQueryable<Coursework> TasksFor(ISchoolWork work, User actor)
    {
        var query = work.Set<Coursework>().Read();
        return actor.Role switch
        {
            Role.Teacher => query.Where(x => x.Assignment.TeacherId == actor.TeacherId),
            Role.Student => query.Where(x => x.Assignment.ClassId == actor.Student!.ClassId && !x.Cancelled),
            _ => query
        };
    }

    private static Audience Target(User user) => user.Role switch
    {
        Role.Student => Audience.Students,
        Role.Teacher => Audience.Teachers,
        _ => Audience.Administrators
    };

    private static IQueryable<SchoolEvent> EventsFor(ISchoolWork work, User actor)
    {
        var target = Target(actor);
        return work.Set<SchoolEvent>().Read().Where(x => actor.Role == Role.Administrator ||
            x.Audience == Audience.Everyone || x.Audience == target);
    }

    public Task<Coursework> GetWorkAsync(int id) => ReadAsync(async (work, actor) =>
        await TasksFor(work, actor).SingleOrDefaultAsync(x => x.Id == id) ?? throw Denied());

    public Task<SchoolEvent> GetEventAsync(int id) => ReadAsync(async (work, actor) =>
        await EventsFor(work, actor).SingleOrDefaultAsync(x => x.Id == id) ?? throw Denied());

    public Task SaveWorkAsync(Coursework input) => WriteAsync(input.Id == 0 ? "Created" : "Updated", "Coursework", async (work, actor) =>
    {
        Valid.Enum(input.Kind);
        var assignment = await ManageAssignment(work, actor, input.AssignmentId);
        var row = await Edit<Coursework>(work, input.Id);
        if (row.Id != 0)
        {
            await ManageAssignment(work, actor, row.AssignmentId);
            if (row.Kind != input.Kind || row.Cancelled) throw Denied();
            if ((row.AssignmentId != input.AssignmentId || row.Maximum != input.Maximum || row.Date != input.Date) &&
                (await work.Set<Grade>().Read().AnyAsync(x => x.CourseworkId == input.Id) ||
                 await work.Set<Completion>().Read().AnyAsync(x => x.CourseworkId == input.Id)))
                throw new SchoolException("Nəticələr qeyd edilib. Təyinat, tarix və maksimum bal sabitdir.",
                    "Recorded results lock the assignment, date and maximum score.");
        }
        if (input.Maximum is < 1 or > 1000 || input.Date > Today.AddYears(3) ||
            (input.Date < Today && (input.Id == 0 || input.Date != row.Date)))
            throw new SchoolException("Tarixi və maksimum balı (1–1000) yoxlayın.", "Check the date and maximum score (1–1000).");
        if (!(await Require<Teacher>(work, assignment.TeacherId)).Active) throw Inactive();
        var title = Valid.Text(input.Title, 130, "Başlıq", "Title");
        if (await work.Set<Coursework>().Read().AnyAsync(x => x.Id != input.Id && x.Kind == input.Kind &&
            x.Date == input.Date && x.Title == title && x.AssignmentId == input.AssignmentId)) throw Duplicate();
        row.Kind = input.Kind;
        row.Date = input.Date;
        row.Title = title;
        row.AssignmentId = assignment.Id;
        row.Maximum = input.Maximum;
        row.Description = Valid.Text(input.Description, 2500, "Təsvir", "Description", true);
        if (input.Kind == WorkKind.Exam)
        {
            if (input.StartMinute is < 0 or >= 1440 || input.Duration is < 5 or > 240 ||
                input.StartMinute + input.Duration > 1440) throw Conflict();
            row.Classroom = Valid.Text(input.Classroom, 40, "Kabinet", "Room").ToUpperInvariant();
            row.StartMinute = input.StartMinute;
            row.Duration = input.Duration;
            var day = (int)input.Date.DayOfWeek;
            if (await work.Set<Lesson>().Read().AnyAsync(x => x.Day == day && x.StartMinute < input.StartMinute + input.Duration &&
                input.StartMinute < x.StartMinute + x.Duration && (x.Classroom == row.Classroom ||
                x.Assignment.ClassId == assignment.ClassId || x.Assignment.TeacherId == assignment.TeacherId)) ||
                await ExamOverlap(work, assignment, input.Date, day, row.StartMinute, row.Duration, row.Classroom, input.Id))
                throw Conflict();
        }
        else
        {
            if (input.Document != null && (input.Document.Length is < 1 or > 5_000_000 || string.IsNullOrWhiteSpace(input.FileName) ||
                input.FileName != Path.GetFileName(input.FileName) || input.FileName.Length > 150 ||
                Path.GetExtension(input.FileName).ToLowerInvariant() is not (".pdf" or ".txt" or ".docx" or ".xlsx")))
                throw new SchoolException("PDF, TXT, DOCX və ya XLSX faylı seçin (ən çox 5 MB).",
                    "Select a PDF, TXT, DOCX or XLSX file up to 5 MB.");
            row.Document = input.Document;
            row.FileName = input.Document == null ? null : input.FileName;
        }
        return row;
    });

    private static SchoolException Conflict() => new("Vaxtı yoxlayın. Sinif, müəllim və ya kabinet məşğul ola bilər.",
        "Check the time. The class, teacher or room may already be booked.");

    private async Task<bool> ExamOverlap(ISchoolWork work, TeachingAssignment assignment, DateOnly? date, int day,
        int start, int duration, string room, int excludeId)
    {
        var today = Today;
        var dates = await work.Set<Coursework>().Read().Where(x => x.Kind == WorkKind.Exam && !x.Cancelled && x.Id != excludeId &&
            (date != null ? x.Date == date : x.Date >= today) && x.StartMinute < start + duration && start < x.StartMinute + x.Duration &&
            (x.Classroom == room || x.Assignment.TeacherId == assignment.TeacherId || x.Assignment.ClassId == assignment.ClassId))
            .Select(x => x.Date).ToListAsync();
        return dates.Any(x => (int)x.DayOfWeek == day);
    }

    public Task CancelWorkAsync(int id) => WriteAsync("Cancelled", "Coursework", async (work, actor) =>
    {
        var row = await Require<Coursework>(work, id);
        await ManageAssignment(work, actor, row.AssignmentId);
        if (row.Cancelled || await work.Set<Grade>().Read().AnyAsync(x => x.CourseworkId == id) ||
            await work.Set<Completion>().Read().AnyAsync(x => x.CourseworkId == id)) throw History();
        row.Cancelled = true;
        return row;
    });

    public Task<List<ResultEntry>> ResultsAsync(int id) => ReadAsync(async (work, actor) =>
    {
        var task = await TasksFor(work, actor).Include(x => x.Assignment).SingleOrDefaultAsync(x => x.Id == id) ?? throw Denied();
        var students = work.Set<Student>().Read().Where(x => x.ClassId == task.Assignment.ClassId && x.Active && x.EnrolledOn <= task.Date);
        if (actor.Role == Role.Student) students = students.Where(x => x.Id == actor.StudentId);
        var results = work.Set<Grade>().Read().Where(x => x.CourseworkId == id);
        var done = work.Set<Completion>().Read().Where(x => x.CourseworkId == id);
        return await students.OrderBy(x => x.LastName).Select(s => new ResultEntry(s.Id, s.FirstName + " " + s.LastName,
            results.Where(x => x.StudentId == s.Id).Select(x => x.RawScore).FirstOrDefault(),
            done.Any(x => x.StudentId == s.Id), results.Where(x => x.StudentId == s.Id).Select(x => x.Notes).FirstOrDefault())).ToListAsync();
    });

    public Task SaveResultsAsync(int id, IReadOnlyList<ResultEntry> entries) =>
        WriteAsync("Results", "Coursework", async (work, actor) =>
        {
            var task = await Require<Coursework>(work, id);
            var assignment = await ManageAssignment(work, actor, task.AssignmentId);
            if (task.Cancelled || (task.Kind == WorkKind.Exam && task.Date > Today)) throw InvalidResult();
            if (entries.Count == 0 || entries.DistinctBy(x => x.StudentId).Count() != entries.Count) throw InvalidResult();
            var grades = await work.Set<Grade>().Query().Where(x => x.CourseworkId == id).ToDictionaryAsync(x => x.StudentId);
            var completions = await work.Set<Completion>().Query().Where(x => x.CourseworkId == id).ToDictionaryAsync(x => x.StudentId);
            foreach (var entry in entries)
            {
                var student = await Require<Student>(work, entry.StudentId);
                ValidateEnrollment(student, assignment, task.Date < Today ? task.Date : Today, false);
                if (entry.Points is int points)
                {
                    if (points < 0 || points > task.Maximum) throw InvalidResult();
                    if (!grades.TryGetValue(entry.StudentId, out var grade))
                    {
                        grade = new Grade { StudentId = entry.StudentId, CourseworkId = id, AssignmentId = task.AssignmentId,
                            Date = task.Kind == WorkKind.Exam ? task.Date : Today,
                            Type = task.Kind == WorkKind.Exam ? AssessmentType.Exam : AssessmentType.Classwork };
                        work.Set<Grade>().Add(grade);
                    }
                    grade.RawScore = points;
                    grade.Score = (int)Math.Round(100m * points / task.Maximum, MidpointRounding.AwayFromZero);
                    grade.Notes = Valid.Text(entry.Notes, 500, "Qeyd", "Notes", true);
                }
                if (task.Kind != WorkKind.Homework) continue;
                if (entry.Done || entry.Points.HasValue || grades.ContainsKey(entry.StudentId))
                {
                    if (!completions.ContainsKey(entry.StudentId))
                        work.Set<Completion>().Add(new() { StudentId = entry.StudentId, CourseworkId = id, Date = Today });
                }
                else if (completions.TryGetValue(entry.StudentId, out var prior))
                    work.Set<Completion>().Remove(prior);
            }
            return task;
        });

    private static SchoolException InvalidResult() => new("Nəticələr üçün tarixi, siyahını və bal həddini yoxlayın.",
        "Check the date, roster and score limit before recording results.");

    public Task SaveEventAsync(SchoolEvent input) => WriteAsync(input.Id == 0 ? "Created" : "Updated", "Events", async (work, _) =>
    {
        Valid.Enum(input.Audience);
        Valid.Enum(input.Category);
        if (input.End < input.Start || input.Start.Year < 2000 || input.End.Year > 2100)
            throw new SchoolException("Tədbirin tarixlərini yoxlayın.", "Check event dates.");
        var row = await Edit<SchoolEvent>(work, input.Id);
        row.Title = Valid.Text(input.Title, 130, "Başlıq", "Title");
        row.Description = Valid.Text(input.Description, 2500, "Təsvir", "Description", true);
        row.Audience = input.Audience;
        row.Category = input.Category;
        row.Start = input.Start;
        row.End = input.End;
        return row;
    }, adminOnly: true);

    public Task DeleteEventAsync(int id) => DeleteDirectoryEntry<SchoolEvent>("Events", id, _ => Task.FromResult(false));

    public Task ExtendLoanAsync(int id, DateOnly due) => WriteAsync("Extended", "BookLoan", async (work, _) =>
    {
        var loan = await Require<BookLoan>(work, id);
        if (loan.ReturnedOn != null || due <= loan.DueOn || due <= Today || due > Today.AddYears(1))
            throw new SchoolException("Açıq veriliş üçün daha gec tarix seçin (ən çox bir il).", "Choose a later due date for an open loan, within one year.");
        loan.DueOn = due;
        return loan;
    }, adminOnly: true);

    public Task<SchoolInfo> SchoolAsync() => ReadAsync((work, _) => School(work));

    private async Task<SchoolInfo> School(ISchoolWork work)
    {
        var name = await work.Set<ApplicationSetting>().Read().Where(x => x.Key == "SchoolName").Select(x => x.Value).FirstOrDefaultAsync();
        var profile = await work.Set<SchoolProfile>().Read().OrderBy(x => x.Id).FirstOrDefaultAsync() ??
            new SchoolProfile { Year = Today.Month >= 9 ? Today.Year : Today.Year - 1 };
        return new(name ?? "EduManager", profile);
    }

    public Task SaveSchoolAsync(SchoolInfo input) => WriteAsync("Updated", "Setting", async (work, _) =>
    {
        var source = input.Profile;
        if (source.Year is < 2000 or > 2100 || source.Term is < 1 or > 2 || source.Language is not ("az" or "en") ||
            source.Satisfactory < 1 || source.Good <= source.Satisfactory || source.Excellent <= source.Good ||
            source.Excellent > 100 || source.Logo?.Length > 2_000_000)
            throw new SchoolException("Tədris ilini, yarımili və artan bal hədlərini yoxlayın.", "Check the school year, semester and increasing score thresholds.");
        var name = await work.Set<ApplicationSetting>().Query().SingleOrDefaultAsync(x => x.Key == "SchoolName");
        if (name == null) { name = new() { Key = "SchoolName" }; work.Set<ApplicationSetting>().Add(name); }
        name.Value = Valid.Text(input.Name, 100, "Məktəbin adı", "School name");
        var profile = await work.Set<SchoolProfile>().Query().OrderBy(x => x.Id).FirstOrDefaultAsync();
        if (profile == null) { profile = new(); work.Set<SchoolProfile>().Add(profile); }
        profile.Address = Valid.Text(source.Address, 250, "Ünvan", "Address", true);
        profile.Contact = Valid.Text(source.Contact, 150, "Əlaqə", "Contact", true);
        profile.ReportHeader = Valid.Text(source.ReportHeader, 200, "Hesabat başlığı", "Report header", true);
        profile.Year = source.Year;
        profile.Term = source.Term;
        profile.Dark = source.Dark;
        profile.Language = source.Language;
        profile.Logo = source.Logo;
        profile.Satisfactory = source.Satisfactory;
        profile.Good = source.Good;
        profile.Excellent = source.Excellent;
        return profile;
    }, adminOnly: true);
}
