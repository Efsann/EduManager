using EduManager.DataAccess;
using EduManager.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduManager.Business;

public sealed partial class SchoolService
{
    public Task<TableData> GetTableAsync(Module module, Filter? filter = null) => ReadAsync(async (work, actor) =>
    {
        var f = filter ?? new();
        if (f.From > f.To)
            throw new SchoolException("Başlanğıc tarixi bitmə tarixindən sonra ola bilməz.",
                "The start date must be on or before the end date.");
        var search = f.Search.Trim();
        if (f.Term is 1 or 2 && f.Year is >= 2000 and <= 2100)
        {
            var start = f.Term == 1 ? new DateOnly(f.Year.Value, 9, 1) : new DateOnly(f.Year.Value + 1, 2, 1);
            var end = f.Term == 1 ? new DateOnly(f.Year.Value + 1, 1, 31) : new DateOnly(f.Year.Value + 1, 8, 31);
            f = f with { From = f.From > start ? f.From : start, To = f.To < end ? f.To : end };
        }
        return module switch
        {
            Module.Exams or Module.Homework => await WorkRows(work, actor, module, f, search),
            Module.Events => await EventRows(work, actor, f, search),
            Module.Students => await StudentRows(work, actor, f, search),
            Module.Teachers => await TeacherRows(work, actor, f, search),
            Module.Classes => await ClassRows(work, actor, f, search),
            Module.Subjects => await SubjectRows(work, actor, search),
            Module.Assignments => await AssignmentRows(work, actor, f, search),
            Module.Grades => await GradeRows(work, actor, f, search),
            Module.Attendance => await AttendanceRows(work, actor, f, search),
            Module.Timetable => await TimetableRows(work, actor, f, search),
            Module.Books => await BookRows(work, actor, f, search),
            Module.Loans => await LoanRows(work, actor, f, search),
            Module.Announcements => await AnnouncementRows(work, actor, f, search),
            Module.Accounts => await AccountRows(work, actor, f, search),
            Module.Audit => await AuditRows(work, actor, f, search),
            Module.Rankings or Module.ClassStatistics or Module.GradeStatistics or Module.AttendanceStatistics =>
                await StatisticsRows(work, actor, module, f, search),
            _ => throw new ArgumentOutOfRangeException(nameof(module))
        };
    });

    public Task<T> GetRecordAsync<T>(int id) where T : Record => ReadAsync(async (work, actor) =>
    {
        if (typeof(T) == typeof(User) || typeof(T) == typeof(AuditLog) || typeof(T) == typeof(ApplicationSetting))
            throw Denied();
        if (typeof(T) != typeof(Grade) && typeof(T) != typeof(Announcement))
            Admin(actor);
        var row = await work.Set<T>().Read().SingleOrDefaultAsync(x => x.Id == id) ?? throw Missing();
        if (row is Grade grade)
            await ManageAssignment(work, actor, grade.AssignmentId);
        if (row is Announcement && actor.Role != Role.Administrator &&
            !await VisibleAnnouncements(work, actor).AnyAsync(x => x.Id == id))
            throw Denied();
        return row;
    });

    public Task<AccountEdit> GetAccountAsync(int id) => ReadAsync(async (work, actor) =>
    {
        Admin(actor);
        return await work.Set<User>().Read().Where(x => x.Id == id)
            .Select(x => new AccountEdit(x.Id, x.Username, x.Role, x.Active, x.TeacherId, x.StudentId, "")).SingleOrDefaultAsync()
            ?? throw Missing();
    });

    public Task<Lookups> GetLookupsAsync() => ReadAsync<Lookups>(async (work, actor) =>
    {
        var assignments = await VisibleAssignments(work, actor)
            .OrderBy(x => x.Class.Name).ThenBy(x => x.Subject.Name)
            .Select(x => new AssignmentChoice(x.Id, x.ClassId, x.SubjectId, x.Class.Name + " · " + x.Subject.Name + " · " +
                x.Teacher.FirstName + " " + x.Teacher.LastName)).ToListAsync();
        var classroomIds = assignments.Select(x => x.ClassId).Distinct().ToArray();
        var subjectIds = assignments.Select(x => x.SubjectId).Distinct().ToArray();
        var classroomQuery = work.Set<SchoolClass>().Read();
        var subjectQuery = work.Set<Subject>().Read();
        var studentQuery = work.Set<Student>().Read();
        var gradeHistory = work.Set<Grade>().Read();
        var attendanceHistory = work.Set<Attendance>().Read();
        if (actor.Role != Role.Administrator)
        {
            classroomQuery = classroomQuery.Where(x => classroomIds.Contains(x.Id));
            subjectQuery = subjectQuery.Where(x => subjectIds.Contains(x.Id));
            studentQuery = actor.Role == Role.Teacher
                ? studentQuery.Where(x => classroomIds.Contains(x.ClassId) ||
                    gradeHistory.Any(g => g.StudentId == x.Id && g.Assignment.TeacherId == actor.TeacherId) ||
                    attendanceHistory.Any(a => a.StudentId == x.Id && a.Assignment.TeacherId == actor.TeacherId))
                : studentQuery.Where(x => x.Id == actor.StudentId);
        }
        var classes = await classroomQuery.OrderBy(x => x.Name).ThenByDescending(x => x.AcademicYear)
            .Select(x => new { x.Id, x.Name, x.AcademicYear }).ToListAsync();
        return new(
            classes.Select(x => new Choice(x.Id, $"{x.Name} · {x.AcademicYear}/{x.AcademicYear + 1}")).ToArray(),
            await subjectQuery.OrderBy(x => x.Name).Select(x => new Choice(x.Id, x.Name)).ToListAsync(),
            actor.Role != Role.Administrator ? [] : await work.Set<Teacher>().Read().OrderBy(x => x.LastName)
                .Select(x => new Choice(x.Id, x.FirstName + " " + x.LastName)).ToListAsync(),
            await studentQuery.OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
                .Select(x => new StudentChoice(x.Id, x.ClassId, x.FirstName + " " + x.LastName)).ToListAsync(),
            assignments,
            actor.Role != Role.Administrator ? [] : await work.Set<Book>().Read().OrderBy(x => x.Title)
                .Select(x => new Choice(x.Id, x.Title)).ToListAsync(),
            actor.Role != Role.Administrator ? [] : await work.Set<Book>().Read().Select(x => x.Category).Distinct().OrderBy(x => x).ToListAsync());
    });

    public Task<IReadOnlyList<(StudentChoice Student, AttendanceStatus? Status, string? Notes)>> GetRosterAsync(int assignmentId, DateOnly date) =>
        ReadAsync<IReadOnlyList<(StudentChoice Student, AttendanceStatus? Status, string? Notes)>>(async (work, actor) =>
        {
            var assignment = await ManageAssignment(work, actor, assignmentId);
            var status = await work.Set<Attendance>().Read().Where(x => x.AssignmentId == assignmentId && x.Date == date)
                .ToDictionaryAsync(x => x.StudentId);
            var ids = status.Keys.ToArray();
            var students = await work.Set<Student>().Read()
                .Where(x => (x.ClassId == assignment.ClassId && x.Active && x.EnrolledOn <= date) || ids.Contains(x.Id))
                .OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
                .Select(x => new StudentChoice(x.Id, x.ClassId, x.FirstName + " " + x.LastName)).ToListAsync();
            return students.Select(x => (x, status.GetValueOrDefault(x.Id)?.Status, status.GetValueOrDefault(x.Id)?.Notes)).ToArray();
        });

    private static async Task<TableData> StudentRows(ISchoolWork work, User actor, Filter f, string search)
    {
        Admin(actor);
        var data = await work.Set<Student>().Read().Include(x => x.Class)
            .Where(x => (f.ClassId == null || x.ClassId == f.ClassId) && (f.StudentId == null || x.Id == f.StudentId) &&
                (f.Gender == null || x.Gender == f.Gender) && (f.Active == null || x.Active == f.Active) &&
                ((x.RegistrationNumber ?? "") + " " + x.FirstName + " " + x.LastName + " " + x.Guardian + " " + x.Phone).Contains(search))
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
            .Select(x => new { x.Id, x.FirstName, x.LastName, Class = x.Class.Name, x.BirthDate, x.Gender, x.Phone, x.Guardian, x.GuardianPhone, x.EnrolledOn, x.Active, x.RegistrationNumber })
            .ToListAsync();
        return new(["FirstName", "LastName", "Class", "BirthDate", "Gender", "Phone", "Guardian", "GuardianPhone", "EnrolledOn", "Active", "RegistrationNumber"],
            data.Select(x => new DataRow(x.Id, x.FirstName, x.LastName, x.Class, x.BirthDate, x.Gender, x.Phone, x.Guardian, x.GuardianPhone, x.EnrolledOn, x.Active, x.RegistrationNumber ?? $"EM-{x.Id:00000}")).ToArray());
    }

    private static async Task<TableData> TeacherRows(ISchoolWork work, User actor, Filter f, string search)
    {
        Admin(actor);
        var data = await work.Set<Teacher>().Read().Where(x => (f.Active == null || x.Active == f.Active) &&
            (x.FirstName + " " + x.LastName + " " + x.Email + " " + (x.Specialization ?? "")).Contains(search)).OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName).ToListAsync();
        var duties = (await work.Set<TeachingAssignment>().Read().Select(x => new { x.TeacherId, Subject = x.Subject.Name, Class = x.Class.Name }).ToListAsync()).ToLookup(x => x.TeacherId);
        return new(["FirstName", "LastName", "Phone", "Email", "Active", "Specialization", "EmployedOn", "Subjects", "Classes"],
            data.Select(x => new DataRow(x.Id, x.FirstName, x.LastName, x.Phone, x.Email, x.Active, x.Specialization, x.EmployedOn,
                string.Join(", ", duties[x.Id].Select(a => a.Subject).Distinct()), string.Join(", ", duties[x.Id].Select(a => a.Class).Distinct()))).ToArray());
    }

    private static async Task<TableData> ClassRows(ISchoolWork work, User actor, Filter f, string search)
    {
        if (actor.Role == Role.Student) throw Denied();
        var assignments = VisibleAssignments(work, actor);
        var data = await work.Set<SchoolClass>().Read()
            .Where(x => (f.ClassId == null || x.Id == f.ClassId) && x.Name.Contains(search) &&
                (actor.Role == Role.Administrator || assignments.Any(a => a.ClassId == x.Id)))
            .OrderByDescending(x => x.AcademicYear).ThenBy(x => x.Name)
            .Select(x => new { x.Id, x.Name, x.AcademicYear, x.Capacity, Supervisor = x.Supervisor == null ? "" :
                x.Supervisor.FirstName + " " + x.Supervisor.LastName, Count = x.Students.Count(s => s.Active) }).ToListAsync();
        var scores = await Grades(work, actor, f, "").GroupBy(g => g.Assignment.ClassId)
            .Select(g => new { Id = g.Key, Average = g.Average(x => (double)x.Score) }).ToDictionaryAsync(x => x.Id);
        var attendance = await AttendanceQuery(work, actor, f, "").GroupBy(a => a.Assignment.ClassId)
            .Select(g => new { Id = g.Key, Rate = g.Average(x => x.Status == AttendanceStatus.Present || x.Status == AttendanceStatus.Late ? 100.0 : 0) })
            .ToDictionaryAsync(x => x.Id);
        return new(["Class", "AcademicYear", "Supervisor", "Capacity", "StudentCount", "Average", "AttendanceRate"],
            data.Select(x => new DataRow(x.Id, x.Name, $"{x.AcademicYear}/{x.AcademicYear + 1}", x.Supervisor, x.Capacity, x.Count,
                scores.GetValueOrDefault(x.Id)?.Average, attendance.GetValueOrDefault(x.Id)?.Rate)).ToArray());
    }

    private static async Task<TableData> SubjectRows(ISchoolWork work, User actor, string search)
    {
        if (actor.Role == Role.Student) throw Denied();
        var assignments = VisibleAssignments(work, actor);
        var data = await work.Set<Subject>().Read()
            .Where(x => (x.Name + " " + x.Code).Contains(search) &&
                (actor.Role == Role.Administrator || assignments.Any(a => a.SubjectId == x.Id)))
            .OrderBy(x => x.Name).ToListAsync();
        return new(["Code", "Subject"], data.Select(x => new DataRow(x.Id, x.Code, x.Name)).ToArray());
    }

    private static async Task<TableData> AssignmentRows(ISchoolWork work, User actor, Filter f, string search)
    {
        if (actor.Role == Role.Student) throw Denied();
        var data = await VisibleAssignments(work, actor).Include(x => x.Class).Include(x => x.Subject).Include(x => x.Teacher)
            .Where(x => (f.ClassId == null || x.ClassId == f.ClassId) && (f.SubjectId == null || x.SubjectId == f.SubjectId) &&
                (f.TeacherId == null || f.TeacherId == x.TeacherId) &&
                (x.Class.Name + " " + x.Subject.Name + " " + x.Teacher.FirstName + " " + x.Teacher.LastName).Contains(search))
            .OrderBy(x => x.Class.Name).ThenBy(x => x.Subject.Name).ToListAsync();
        return new(["Class", "Subject", "Teacher"],
            data.Select(x => new DataRow(x.Id, x.Class.Name, x.Subject.Name, x.Teacher.FullName)).ToArray());
    }

    private static IQueryable<TeachingAssignment> VisibleAssignments(ISchoolWork work, User actor)
    {
        var list = work.Set<TeachingAssignment>().Read();
        return actor.Role switch
        {
            Role.Administrator => list,
            Role.Teacher => list.Where(x => x.TeacherId == actor.TeacherId),
            _ => list.Where(x => x.ClassId == actor.Student!.ClassId)
        };
    }

    private static IQueryable<Grade> Grades(ISchoolWork work, User actor, Filter f, string search) =>
        work.Set<Grade>().Read().Where(x =>
            (actor.Role == Role.Administrator || (actor.Role == Role.Teacher && x.Assignment.TeacherId == actor.TeacherId) ||
                (actor.Role == Role.Student && x.StudentId == actor.StudentId)) &&
            (f.ClassId == null || x.Assignment.ClassId == f.ClassId) &&
            (f.SubjectId == null || x.Assignment.SubjectId == f.SubjectId) &&
            (f.StudentId == null || x.StudentId == f.StudentId) &&
            (f.Assessment == null || x.Type == f.Assessment) && (f.TeacherId == null || x.Assignment.TeacherId == f.TeacherId) &&
            (f.AssignmentId == null || x.AssignmentId == f.AssignmentId) &&
            (f.From == null || x.Date >= f.From) && (f.To == null || x.Date <= f.To) &&
            (x.Student.FirstName + " " + x.Student.LastName + " " + x.Assignment.Subject.Name).Contains(search));

    private static async Task<TableData> GradeRows(ISchoolWork work, User actor, Filter f, string search)
    {
        var data = await Grades(work, actor, f, search).OrderByDescending(x => x.Date).ThenBy(x => x.Student.LastName)
            .Select(x => new { x.Id, Student = x.Student.FirstName + " " + x.Student.LastName, Class = x.Assignment.Class.Name,
                Subject = x.Assignment.Subject.Name, x.Date, x.Type, x.Score, Title = x.Coursework == null ? x.Title : x.Coursework.Title, x.Notes }).ToListAsync();
        var profile = await work.Set<SchoolProfile>().Read().FirstOrDefaultAsync() ?? new();
        return new(["Student", "Class", "Subject", "Date", "Assessment", "Score", "Level", "Title", "Notes"],
            data.Select(x => new DataRow(x.Id, x.Student, x.Class, x.Subject, x.Date, x.Type, x.Score, profile.Band(x.Score), x.Title, x.Notes)).ToArray());
    }

    private static IQueryable<Attendance> AttendanceQuery(ISchoolWork work, User actor, Filter f, string search) =>
        work.Set<Attendance>().Read().Where(x =>
            (actor.Role == Role.Administrator || (actor.Role == Role.Teacher && x.Assignment.TeacherId == actor.TeacherId) ||
                (actor.Role == Role.Student && x.StudentId == actor.StudentId)) &&
            (f.ClassId == null || x.Assignment.ClassId == f.ClassId) &&
            (f.SubjectId == null || x.Assignment.SubjectId == f.SubjectId) &&
            (f.StudentId == null || x.StudentId == f.StudentId) &&
            (f.AssignmentId == null || x.AssignmentId == f.AssignmentId) &&
            (f.From == null || x.Date >= f.From) && (f.To == null || x.Date <= f.To) &&
            (x.Student.FirstName + " " + x.Student.LastName + " " + x.Assignment.Subject.Name).Contains(search));

    private static async Task<TableData> AttendanceRows(ISchoolWork work, User actor, Filter f, string search)
    {
        var data = await AttendanceQuery(work, actor, f, search).OrderByDescending(x => x.Date).ThenBy(x => x.Student.LastName)
            .Select(x => new { x.AssignmentId, Student = x.Student.FirstName + " " + x.Student.LastName, Class = x.Assignment.Class.Name,
                Subject = x.Assignment.Subject.Name, x.Date, x.Status, x.Notes }).ToListAsync();
        return new(["Student", "Class", "Subject", "Date", "Status", "Notes"],
            data.Select(x => new DataRow(x.AssignmentId, x.Student, x.Class, x.Subject, x.Date, x.Status, x.Notes)).ToArray());
    }

    private static async Task<TableData> TimetableRows(ISchoolWork work, User actor, Filter f, string search)
    {
        var data = await work.Set<Lesson>().Read()
            .Where(x => (actor.Role == Role.Administrator ||
                (actor.Role == Role.Teacher && x.Assignment.TeacherId == actor.TeacherId) ||
                (actor.Role == Role.Student && x.Assignment.ClassId == actor.Student!.ClassId)) &&
                (f.ClassId == null || x.Assignment.ClassId == f.ClassId) &&
                (f.SubjectId == null || x.Assignment.SubjectId == f.SubjectId) &&
                (f.TeacherId == null || x.Assignment.TeacherId == f.TeacherId) && (f.Day == null || x.Day == f.Day) && (f.Room == null || x.Classroom == f.Room) &&
                (x.Assignment.Subject.Name + " " + x.Assignment.Class.Name + " " + x.Classroom).Contains(search))
            .OrderBy(x => x.Day).ThenBy(x => x.StartMinute)
            .Select(x => new { x.Id, x.Day, x.StartMinute, x.Duration, x.Classroom, Class = x.Assignment.Class.Name,
                Subject = x.Assignment.Subject.Name, Teacher = x.Assignment.Teacher.FirstName + " " + x.Assignment.Teacher.LastName })
            .ToListAsync();
        return new(["Day", "Start", "Duration", "Subject", "Teacher", "Class", "Classroom"],
            data.Select(x => new DataRow(x.Id, (DayOfWeek)x.Day, new TimeOnly(x.StartMinute / 60, x.StartMinute % 60),
                x.Duration, x.Subject, x.Teacher, x.Class, x.Classroom)).ToArray());
    }
}
