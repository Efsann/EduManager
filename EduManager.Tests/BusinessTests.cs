using System.Text;
using ClosedXML.Excel;
using EduManager.Business;
using EduManager.DataAccess;
using EduManager.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EduManager.Tests;

public sealed partial class BusinessTests : IAsyncLifetime
{
    private readonly SqliteConnection connection = new("Data Source=:memory:;Foreign Keys=True");
    private readonly TimeProvider clock = new TestClock();
    private readonly SchoolSession session = new();
    private ISchoolStore store = null!;
    private SchoolService service = null!;
    private static readonly DateOnly Today = new(2026, 12, 4);

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<SchoolDbContext>().UseSqlite(connection).Options;
        await using var context = new SchoolDbContext(options);
        await context.Database.EnsureCreatedAsync();
        store = new EfSchoolStore(options);
        service = new SchoolService(store, session, clock);
    }

    public async Task DisposeAsync() => await connection.DisposeAsync();

    [Theory]
    [InlineData("admin", "EduAdmin!2026", Role.Administrator)]
    [InlineData("muellim", "EduTeacher!2026", Role.Teacher)]
    [InlineData("sagird", "EduStudent!2026", Role.Student)]
    public async Task DemoLoginWorksForEachRole(string name, string password, Role role)
    {
        await new SchoolSetup(store, clock).InitializeAsync(demo: true);
        var result = await service.LoginAsync(name, password);
        Assert.Equal(role, result.Role);
        session.Logout();
        await Assert.ThrowsAsync<SchoolException>(() => service.GetDashboardAsync());
    }

    [Fact]
    public async Task SeedIsRepeatableAndDashboardUsesRealCounts()
    {
        var setup = new SchoolSetup(store, clock);
        await setup.InitializeAsync(demo: true);
        await setup.InitializeAsync(demo: true);
        await service.LoginAsync("admin", "EduAdmin!2026");
        var dashboard = await service.GetDashboardAsync();
        Assert.Equal(120, dashboard.Students);
        Assert.Equal(16, dashboard.Teachers);
        Assert.Equal(10, dashboard.Classes);
        Assert.Equal(12, dashboard.Subjects);
        Assert.Equal(120, dashboard.Today.Total);
        Assert.Equal(1080, dashboard.GradeDistribution.Sum(x => x.Value));
        Assert.Equal(7, dashboard.WeeklyAttendance.Count);
        Assert.NotEmpty(dashboard.Overdue);
        Assert.Equal(250, (await service.GetTableAsync(Module.Timetable)).Rows.Count);
    }

    [Fact]
    public async Task AuthorizationLimitsGradeAttendanceTimetableAndAnnouncements()
    {
        await DemoAdministrator();
        var studentId = (await service.GetAccountAsync((await service.GetTableAsync(Module.Accounts, new("sagird"))).Rows.Single().Id)).StudentId;
        var all = await service.GetLookupsAsync();
        await service.LoginAsync("muellim", "EduTeacher!2026");
        var teacher = (await service.GetLookupsAsync()).Assignments;
        var unauthorized = all.Assignments.First(x => !teacher.Any(y => y.Id == x.Id));
        var owned = teacher[0];
        var learner = all.Students.First(x => x.ClassId == owned.ClassId);
        await service.SaveGradeAsync(new Grade { AssignmentId = owned.Id, StudentId = learner.Id,
            Date = Today, Score = 90, Type = AssessmentType.Exam });
        var ownedGrade = (await service.GetTableAsync(Module.Grades, new(StudentId: learner.Id, From: Today))).Rows.Single();
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveGradeAsync(new Grade
        {
            Id = ownedGrade.Id, AssignmentId = unauthorized.Id, StudentId = learner.Id, Date = Today, Score = 98
        }));
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveAttendanceAsync(unauthorized.Id, Today, [new(learner.Id, AttendanceStatus.Present)]));
        await Assert.ThrowsAsync<SchoolException>(() => service.GetTableAsync(Module.Students));
        Assert.All((await service.GetTableAsync(Module.Timetable)).Rows, row =>
            Assert.Equal("Zəhra Məmmədov", row.Values[4]));
        Assert.DoesNotContain((await service.GetTableAsync(Module.Announcements)).Rows, row => Equals(row.Values[2], Audience.Students));
        await service.LoginAsync("sagird", "EduStudent!2026");
        Assert.NotEmpty((await service.GetTableAsync(Module.Grades, new(StudentId: studentId))).Rows);
        Assert.Empty((await service.GetTableAsync(Module.Grades, new(StudentId: all.Students.First(x => x.Id != studentId).Id))).Rows);
        Assert.NotEmpty((await service.GetTableAsync(Module.Attendance)).Rows);
        Assert.All((await service.GetTableAsync(Module.Timetable)).Rows, row => Assert.Equal("5A", row.Values[5]));
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveGradeAsync(new Grade()));
        await Assert.ThrowsAsync<SchoolException>(() => service.GetTableAsync(Module.Rankings));
        await Assert.ThrowsAsync<SchoolException>(() => service.GetTableAsync(Module.Accounts));


    }

    [Fact]
    public async Task StudentCrudEnforcesCapacityAndPreservesHistory()
    {
        await DemoAdministrator();
        var lists = await service.GetLookupsAsync();
        var schoolClass = lists.Classes[0].Id;
        var student = NewStudent(schoolClass);
        await service.SaveStudentAsync(student);
        var row = (await service.GetTableAsync(Module.Students, new("Təcrübə"))).Rows.Single();
        student.Id = row.Id;
        student.Address = "Yeni ünvan";
        await service.SaveStudentAsync(student);
        Assert.Equal(student.Address, (await service.GetRecordAsync<Student>(row.Id)).Address);
        await service.DeleteStudentAsync(row.Id);
        Assert.Empty((await service.GetTableAsync(Module.Students, new("Təcrübə"))).Rows);

        var classRow = await service.GetRecordAsync<SchoolClass>(schoolClass);
        classRow.Capacity = 12;
        await service.SaveClassAsync(classRow);
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveStudentAsync(NewStudent(schoolClass)));
        var historical = lists.Students.First(x => x.ClassId == schoolClass);
        await service.DeleteStudentAsync(historical.Id);
        Assert.False((await service.GetRecordAsync<Student>(historical.Id)).Active);
        Assert.NotEmpty((await service.GetTableAsync(Module.Grades, new(StudentId: historical.Id))).Rows);
        await Assert.ThrowsAsync<SchoolException>(() => service.DeleteClassAsync(schoolClass));
    }

    [Fact]
    public async Task SubjectsAndClassesSupportCrudAndRejectDuplicates()
    {
        await DemoAdministrator();
        await service.SaveSubjectAsync(new Subject { Name = "Sınaq fənni", Code = "SNQ01" });
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveSubjectAsync(new Subject { Name = "Sınaq fənni", Code = "SNQ01" }));
        var subjectId = (await service.GetTableAsync(Module.Subjects, new("SNQ01"))).Rows.Single().Id;
        await service.SaveSubjectAsync(new Subject { Id = subjectId, Name = "Elmi sınaq", Code = "SNQ02" });
        await service.DeleteSubjectAsync(subjectId);
        Assert.Empty((await service.GetTableAsync(Module.Subjects, new("SNQ02"))).Rows);
        await service.SaveClassAsync(new SchoolClass { Name = "9X", Capacity = 10, AcademicYear = 2026 });
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveClassAsync(new SchoolClass { Name = "9x", Capacity = 10, AcademicYear = 2026 }));
        var id = (await service.GetTableAsync(Module.Classes, new("9X"))).Rows.Single().Id;
        await service.DeleteClassAsync(id);
        Assert.Empty((await service.GetTableAsync(Module.Classes, new("9X"))).Rows);
    }

    [Fact]
    public async Task AccountActivationAndPasswordChangeInvalidateOtherSessions()
    {
        await DemoAdministrator();
        var teacher = await service.GetAccountAsync((await service.GetTableAsync(Module.Accounts, new("muellim"))).Rows.Single().Id);
        var remote = new SchoolService(store, new SchoolSession(), clock);
        await remote.LoginAsync("muellim", "EduTeacher!2026");
        await service.SaveAccountAsync(teacher with { Active = false });
        await Assert.ThrowsAsync<SchoolException>(() => remote.GetDashboardAsync());
        await Assert.ThrowsAsync<SchoolException>(() => remote.LoginAsync("muellim", "EduTeacher!2026"));
        await service.SaveAccountAsync(teacher with { Active = true });
        await remote.LoginAsync("muellim", "EduTeacher!2026");
        var another = new SchoolService(store, new SchoolSession(), clock);
        await another.LoginAsync("muellim", "EduTeacher!2026");
        const string newPassword = "Temporary!2026";
        await remote.ChangePasswordAsync("EduTeacher!2026", newPassword);
        await Assert.ThrowsAsync<SchoolException>(() => another.GetDashboardAsync());
        Assert.NotNull(await remote.GetDashboardAsync());
        await Assert.ThrowsAsync<SchoolException>(() => remote.LoginAsync("muellim", "EduTeacher!2026"));
        Assert.Equal(Role.Teacher, (await remote.LoginAsync("muellim", newPassword)).Role);
    }

    [Fact]
    public async Task GradesRejectInvalidDuplicatesAndReturnNullableEmptySummary()
    {
        await DemoAdministrator();
        var (assignment, student) = await TeachingPair();
        var filter = new Filter(StudentId: student, AssignmentId: assignment, From: Today);
        Assert.Null((await service.GetGradeSummaryAsync(filter)).Average);
        var grade = new Grade { StudentId = student, AssignmentId = assignment, Date = Today, Score = 101, Type = AssessmentType.Quiz };
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveGradeAsync(grade));
        grade.Score = 0;
        await service.SaveGradeAsync(grade);
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveGradeAsync(grade));
        grade.Score = 100;
        grade.Type = AssessmentType.Exam;
        await service.SaveGradeAsync(grade);
        Assert.Equal(new GradeSummary(2, 50, 0, 100), await service.GetGradeSummaryAsync(filter));
        var id = (await service.GetTableAsync(Module.Grades, filter)).Rows.First().Id;
        await service.DeleteGradeAsync(id);
        Assert.Equal(1, (await service.GetGradeSummaryAsync(filter)).Count);
        Assert.NotEmpty((await service.GetTableAsync(Module.GradeStatistics, filter)).Rows);
        Assert.NotEmpty((await service.GetTableAsync(Module.Rankings, filter)).Rows);
    }

    [Fact]
    public async Task AttendanceBulkIsAtomicAndUpsertsOneRecordPerSession()
    {
        await DemoAdministrator();
        var lists = await service.GetLookupsAsync();
        var assignment = lists.Assignments[0];
        var ids = lists.Students.Where(x => x.ClassId == assignment.ClassId).Take(4).Select(x => x.Id).ToArray();
        var date = Today.AddDays(-1);
        var filter = new Filter(AssignmentId: assignment.Id, From: date, To: date);
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveAttendanceAsync(assignment.Id, date,
            [new(ids[0], AttendanceStatus.Present), new(999999, AttendanceStatus.Present)]));
        Assert.Empty((await service.GetTableAsync(Module.Attendance, filter)).Rows);
        var statuses = Enum.GetValues<AttendanceStatus>();
        await service.SaveAttendanceAsync(assignment.Id, date, ids.Select((id, i) => new AttendanceMark(id, statuses[i])).ToArray());
        Assert.Equal(50, (await service.GetAttendanceSummaryAsync(filter)).Rate);
        await service.SaveAttendanceAsync(assignment.Id, date, [new(ids[1], AttendanceStatus.Present)]);
        Assert.Equal(75, (await service.GetAttendanceSummaryAsync(filter)).Rate);
        Assert.Equal(4, (await service.GetTableAsync(Module.Attendance, filter)).Rows.Count);
        Assert.NotEmpty((await service.GetTableAsync(Module.AttendanceStatistics, filter)).Rows);
        Assert.NotEmpty(await service.GetRosterAsync(assignment.Id, date));
    }

    [Fact]
    public async Task TimetableBlocksClassRoomAndTeacherOverlapAndAllowsBackToBack()
    {
        await DemoAdministrator();
        await using var work = store.Open();
        var lessons = await work.Set<Lesson>().Read().Include(x => x.Assignment).ToListAsync();
        var first = lessons.First(x => x.Day == 1 && x.StartMinute == 540);
        var assignments = await work.Set<TeachingAssignment>().Read().ToListAsync();
        var proposed = new Lesson { Day = first.Day, StartMinute = 541, Duration = 10, Classroom = "NEW",
            AssignmentId = assignments.First(x => x.ClassId == first.Assignment.ClassId && x.TeacherId != first.Assignment.TeacherId).Id };
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveLessonAsync(proposed));
        proposed.AssignmentId = assignments.First(x => x.ClassId != first.Assignment.ClassId && x.TeacherId == first.Assignment.TeacherId).Id;
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveLessonAsync(proposed));
        var unused = assignments.First(x => x.ClassId != first.Assignment.ClassId && !lessons.Any(l => l.Day == 1 && l.StartMinute == 540 && l.Assignment.TeacherId == x.TeacherId));
        proposed.AssignmentId = unused.Id;
        proposed.Classroom = first.Classroom.ToLowerInvariant();
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveLessonAsync(proposed));
        proposed.AssignmentId = first.AssignmentId;
        proposed.StartMinute = 585;
        await service.SaveLessonAsync(proposed);
    }

    [Fact]
    public async Task LoansMaintainInventoryAndDisallowDuplicateReturn()
    {
        await DemoAdministrator();
        await service.SaveBookAsync(new Book { Title = "Sınaq kitabı", Author = "Aysel Məmmədli", Category = "Tədris",
            Isbn = "0-306-40615-2", TotalCopies = 1 });
        var book = (await service.GetTableAsync(Module.Books, new("Sınaq kitabı"))).Rows.Single().Id;
        var students = (await service.GetLookupsAsync()).Students;
        await service.BorrowAsync(book, students[0].Id, Today.AddDays(5));
        await Assert.ThrowsAsync<SchoolException>(() => service.BorrowAsync(book, students[1].Id, Today.AddDays(5)));
        Assert.Equal(0, (await service.GetRecordAsync<Book>(book)).AvailableCopies);
        var loan = (await service.GetTableAsync(Module.Loans, new(BookId: book))).Rows.Single().Id;
        await service.ReturnAsync(loan);
        await Assert.ThrowsAsync<SchoolException>(() => service.ReturnAsync(loan));
        Assert.Equal(1, (await service.GetRecordAsync<Book>(book)).AvailableCopies);
        await Assert.ThrowsAsync<SchoolException>(() => service.DeleteBookAsync(book));
    }

    [Fact]
    public async Task CsvAndExcelPreserveUnicodeAndEscapeSpreadsheetFormulas()
    {
        await DemoAdministrator();
        var students = await service.GetTableAsync(Module.Students, new(ClassId: (await service.GetLookupsAsync()).Classes[0].Id));
        Assert.Equal(12, students.Rows.Count);
        object?[][] rows = [[students.Rows[0].Values[0], "Şagird, \"Əli\"", "=2+3", 91, Today]];
        string[] columns = ["Ad", "Mətn", "Dəyər", "Bal", "Tarix"];
        using var csv = new MemoryStream();
        await ReportExport.CsvAsync(csv, columns, rows);
        Assert.True(csv.ToArray().AsSpan().StartsWith(Encoding.UTF8.GetPreamble()));
        Assert.Contains("\"Şagird, \"\"Əli\"\"\"", Encoding.UTF8.GetString(csv.ToArray()));
        Assert.Contains("'=2+3", Encoding.UTF8.GetString(csv.ToArray()));
        using var excel = new MemoryStream();
        ReportExport.Excel(excel, columns, rows);
        excel.Position = 0;
        using var workbook = new XLWorkbook(excel);
        var sheet = workbook.Worksheet(1);
        Assert.Equal("Mətn", sheet.Cell("B1").GetString());
        Assert.Equal("=2+3", sheet.Cell("C2").GetString());
        Assert.False(sheet.Cell("C2").HasFormula);
        Assert.Equal(91, sheet.Cell("D2").GetValue<int>());
        Assert.Equal(Today, DateOnly.FromDateTime(sheet.Cell("E2").GetDateTime()));
    }

    [Fact]
    public void ThemeLanguageAndConnectionSurviveNewFileStoreInstance()
    {
        var path = Path.Combine(Path.GetTempPath(), $"EduManagerPreferences_{Guid.NewGuid():N}.json");
        try
        {
            var options = new UserPreferences("en", true, @"(localdb)\MSSQLLocalDB", "SchoolDB");
            new PreferenceFile(path).Save(options);
            Assert.Equal(options, new PreferenceFile(path).Load());
            new PreferenceFile(path).Save(options with { Dark = false, Language = "az" });
            Assert.False(new PreferenceFile(path).Load().Dark);
            Assert.Equal("az", new PreferenceFile(path).Load().Language);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public void PasswordHashesUseDifferentSaltsAndRejectInvalidValues()
    {
        var password = "HashTest!2026";
        var first = Passwords.Hash(password);
        var second = Passwords.Hash(password);
        Assert.NotEqual(first, second);
        Assert.True(Passwords.Verify(password, first));
        Assert.False(Passwords.Verify("Different!2026", first));
        Assert.False(Passwords.Verify(password, "malformed"));
        Assert.Throws<SchoolException>(() => Passwords.Validate("short"));
    }

    private async Task DemoAdministrator()
    {
        await new SchoolSetup(store, clock).InitializeAsync(demo: true);
        await service.LoginAsync("admin", "EduAdmin!2026");
    }

    private async Task<(int Assignment, int Student)> TeachingPair()
    {
        var lists = await service.GetLookupsAsync();
        var assignment = lists.Assignments[0];
        return (assignment.Id, lists.Students.First(s => s.ClassId == assignment.ClassId).Id);
    }

    private static Student NewStudent(int classId) => new() { FirstName = "Təcrübə", LastName = "Əliyev",
        Guardian = "Aynur Əliyeva", GuardianPhone = "050 000 00 00", Address = "Bakı", BirthDate = Today.AddYears(-12),
        EnrolledOn = Today, ClassId = classId };

    private sealed class TestClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
