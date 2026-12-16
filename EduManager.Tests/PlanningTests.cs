using EduManager.Business;
using EduManager.Entities;
using ClosedXML.Excel;

namespace EduManager.Tests;

public sealed partial class BusinessTests
{
    [Fact]
    public async Task ExamScoresNormalizeWithoutDuplicateJournalEntriesAndRespectConflicts()
    {
        await DemoAdministrator();
        var (assignment, student) = await TeachingPair();
        var exam = new Coursework { AssignmentId = assignment, Title = "Yoxlama 42", Date = Today,
            Kind = WorkKind.Exam, StartMinute = 1080, Duration = 45, Classroom = "Q42", Maximum = 40 };
        await service.SaveWorkAsync(exam);
        var id = Assert.Single((await service.GetTableAsync(Module.Exams, new("Yoxlama 42"))).Rows).Id;
        exam.Title = "Conflict";
        exam.StartMinute += 44;
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveWorkAsync(exam));
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveLessonAsync(new Lesson
            { AssignmentId = assignment, Day = (int)Today.DayOfWeek, StartMinute = 1081, Duration = 15, Classroom = "Q43" }));
        var row = new ResultEntry(student, "", 30, true, "Qeyd");
        await service.SaveResultsAsync(id, [row]);
        await service.SaveResultsAsync(id, [row with { Points = 37 }]);
        var score = Assert.Single((await service.GetTableAsync(Module.Grades, new(StudentId: student, From: Today))).Rows);
        Assert.Equal(93, score.Values[5]);
        Assert.Equal("Yoxlama 42", score.Values[7]);
        Assert.Equal(37, (await service.ResultsAsync(id)).Single(x => x.StudentId == student).Points);
        await Assert.ThrowsAsync<SchoolException>(() => service.DeleteGradeAsync(score.Id));
        await Assert.ThrowsAsync<SchoolException>(() => service.CancelWorkAsync(id));
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveResultsAsync(id, [row with { Points = 41 }]));
    }

    [Fact]
    public async Task TeacherCanOnlySetOwnHomeworkAndStudentOnlySeesPersonalResults()
    {
        await DemoAdministrator();
        var all = await service.GetLookupsAsync();
        await service.LoginAsync("sagird", "EduStudent!2026");
        var me = Assert.Single((await service.GetLookupsAsync()).Students);
        await service.LoginAsync("muellim", "EduTeacher!2026");
        var mine = (await service.GetLookupsAsync()).Assignments;
        var own = mine.First(x => x.ClassId == me.ClassId);
        var other = all.Assignments.First(x => mine.All(m => m.Id != x.Id));
        var work = new Coursework { AssignmentId = other.Id, Kind = WorkKind.Homework, Date = Today.AddDays(1),
            Title = "Gündəlik 77", FileName = "tasks.txt", Document = "Tapşırıq"u8.ToArray(), Maximum = 20 };
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveWorkAsync(work));
        work.AssignmentId = own.Id;
        work.FileName = "bad.exe";
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveWorkAsync(work));
        work.FileName = "tasks.txt";
        await service.SaveWorkAsync(work);
        var id = Assert.Single((await service.GetTableAsync(Module.Homework, new("Gündəlik 77"))).Rows).Id;
        var results = await service.ResultsAsync(id);
        var friend = results.First(x => x.StudentId != me.Id);
        await service.SaveResultsAsync(id, [friend with { Points = 12 }, new(me.Id, "", null, true, null)]);
        await service.LoginAsync("sagird", "EduStudent!2026");
        var result = Assert.Single(await service.ResultsAsync(id));
        Assert.Equal(me.Id, result.StudentId);
        Assert.True(result.Done);
        Assert.Null(result.Points);
        Assert.Equal(work.Document, (await service.GetWorkAsync(id)).Document);
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveResultsAsync(id, [friend]));
        await Assert.ThrowsAsync<SchoolException>(() => service.GetRecordAsync<Student>(friend.StudentId));
        Assert.Empty((await service.GetTableAsync(Module.Grades, new(StudentId: friend.StudentId))).Rows);
        Assert.Empty(await service.SearchAsync("EM-000"));
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveWorkAsync(work));
        await Assert.ThrowsAsync<SchoolException>(() => service.JournalAsync(own.Id, Today, AssessmentType.Quiz));
    }

    [Fact]
    public async Task EmptyDatabaseHasNoInventedStatisticsOrAlerts()
    {
        await new SchoolSetup(store, clock).InitializeAsync(false, "EmptyDB!2026a");
        await Assert.ThrowsAsync<SchoolException>(() => service.LoginAsync("admin", "incorrect"));
        await service.LoginAsync("admin", "EmptyDB!2026a");
        var insights = await service.InsightsAsync();
        Assert.Null(insights.Rate);
        Assert.Empty(insights.BySubject);
        Assert.All(insights.Monthly, x => Assert.True(double.IsNaN(x.Value)));
        Assert.Null((await service.GetDashboardAsync()).AverageGrade);
        Assert.Empty(await service.NotificationsAsync());
        Assert.Empty(await service.CalendarAsync(Today, Today.AddMonths(1)));
    }

    [Fact]
    public async Task TeacherBulkJournalAndAttendancePersistNotesAndRejectPartialWrites()
    {
        await DemoAdministrator();
        await service.LoginAsync("muellim", "EduTeacher!2026");
        var (assignment, student) = await TeachingPair();
        var roster = await service.GetRosterAsync(assignment, Today);
        var second = roster.First(x => x.Student.Id != student).Student.Id;
        var first = new ResultEntry(student, "", 100, false, "Şərh");
        var next = new ResultEntry(second, "", 0, false, null);
        Task Write(params ResultEntry[] entries) => service.SaveJournalAsync(assignment, Today, AssessmentType.Quiz, "Sınaq", entries);
        await Write(first, next);
        await Write(first with { Points = 96 });
        await Assert.ThrowsAsync<SchoolException>(() => Write(first, next with { Points = 101 }));
        var grades = await service.JournalAsync(assignment, Today, AssessmentType.Quiz);
        Assert.Equal(2, grades.Count);
        Assert.Equal(48, grades.Average(x => x.Score));
        Assert.Equal("Şərh", grades.Single(x => x.StudentId == student).Notes);
        await service.SaveAttendanceAsync(assignment, Today, [new(student, AttendanceStatus.Late, "Avtobus"), new(second, AttendanceStatus.Excused)]);
        var updated = await service.GetRosterAsync(assignment, Today);
        Assert.Equal("Avtobus", updated.Single(x => x.Student.Id == student).Notes);
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveAttendanceAsync(assignment, Today.AddDays(1), [new(student, AttendanceStatus.Absent)]));
        Assert.Equal(50, AttendanceSummary.From([AttendanceStatus.Late, AttendanceStatus.Excused]).Rate);
    }

    [Fact]
    public async Task SchoolProfileAndGradeBandsPersistAndRejectInvalidOrder()
    {
        await DemoAdministrator();
        var info = await service.SchoolAsync();
        var profile = info.Profile;
        profile.Term = 2;
        profile.Excellent = 96;
        profile.Dark = true;
        profile.Language = "en";
        profile.ReportHeader = "Hesabat";
        await service.SaveSchoolAsync(new("Bakı sınaq məktəbi", profile));
        var reopened = new SchoolService(store, new SchoolSession(), clock);
        await reopened.LoginAsync("admin", "EduAdmin!2026");
        var read = await reopened.SchoolAsync();
        Assert.Equal("Bakı sınaq məktəbi", read.Name);
        Assert.Equal(GradeBand.Good, read.Profile.Band(95));
        Assert.Equal(GradeBand.Excellent, read.Profile.Band(96));
        Assert.Equal(("en", true), (read.Profile.Language, read.Profile.Dark));
        profile.Good = 96;
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveSchoolAsync(info));
        await service.LoginAsync("muellim", "EduTeacher!2026");
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveSchoolAsync(read));
    }

    [Fact]
    public async Task EventsAnnouncementsCalendarAndReceiptsEnforceAudience()
    {
        await DemoAdministrator();
        var eventRow = new SchoolEvent { Audience = Audience.Teachers, Title = "Yalnız heyət", Start = Today, End = Today.AddDays(2) };
        await service.SaveEventAsync(eventRow);
        var id = (await service.SearchAsync(eventRow.Title)).Single().Id;
        await service.SaveAnnouncementAsync(new() { Title = "Gizli elan", Body = "Yalnız heyət", Audience = Audience.Teachers,
            PublishedOn = Today, Active = true, ExpiresOn = Today.AddDays(1) });
        await service.SaveAnnouncementAsync(new() { Title = "Arxiv elan", Body = "Mətn", Audience = Audience.Everyone,
            PublishedOn = Today.AddDays(-2), Active = true, ExpiresOn = Today.AddDays(-1) });
        await service.LoginAsync("muellim", "EduTeacher!2026");
        var notice = (await service.NotificationsAsync()).Single(x => x.Item.Title == "Gizli elan");
        Assert.False(notice.Read);
        await service.MarkReadAsync(notice.Item.Key);
        await service.MarkReadAsync(notice.Item.Key);
        Assert.True((await service.NotificationsAsync()).Single(x => x.Item.Key == notice.Item.Key).Read);
        Assert.Contains(await service.CalendarAsync(Today.AddDays(1), Today.AddDays(1)), x => x.Title == eventRow.Title);
        await service.LoginAsync("sagird", "EduStudent!2026");
        Assert.Empty(await service.SearchAsync("Yalnız heyət"));
        Assert.Empty(await service.SearchAsync("Arxiv elan"));
        await Assert.ThrowsAsync<SchoolException>(() => service.GetEventAsync(id));
        await Assert.ThrowsAsync<SchoolException>(() => service.DeleteEventAsync(id));
        await service.LoginAsync("admin", "EduAdmin!2026");
        await service.DeleteEventAsync(id);
    }

    [Fact]
    public async Task RegistrationTeacherAndAssignmentAreSearchableAfterEditing()
    {
        await DemoAdministrator();
        var lists = await service.GetLookupsAsync();
        var student = NewStudent(lists.Classes.First().Id);
        student.RegistrationNumber = "ID-TEST";
        await service.SaveStudentAsync(student);
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveStudentAsync(student));
        var row = await service.GetRecordAsync<Student>(Assert.Single(await service.SearchAsync("ID-TEST")).Id);
        row.Notes = "Qeyd";
        row.ClassId = lists.Classes.Last().Id;
        await service.SaveStudentAsync(row);
        Assert.Equal("Qeyd", (await service.GetRecordAsync<Student>(row.Id)).Notes);
        var teacher = new Teacher { FirstName = "Aysu", LastName = "Sınaqlı", Email = "test@example.org", Specialization = "Rəsm", EmployedOn = Today };
        await service.SaveTeacherAsync(teacher);
        var teacherId = Assert.Single(await service.SearchAsync("Sınaqlı")).Id;
        await service.SaveSubjectAsync(new() { Code = "TST", Name = "Tətbiqi rəsm" });
        var subjectId = Assert.Single(await service.SearchAsync("Tətbiqi rəsm")).Id;
        var assignment = new TeachingAssignment { TeacherId = teacherId, SubjectId = subjectId, ClassId = row.ClassId };
        await service.SaveAssignmentAsync(assignment);
        await Assert.ThrowsAsync<SchoolException>(() => service.SaveAssignmentAsync(assignment));
        Assert.Single((await service.GetTableAsync(Module.Assignments, new(TeacherId: teacherId))).Rows);
    }

    [Fact]
    public async Task TeacherDeletionRequiresAnAdministratorAndAnUnlinkedRecord()
    {
        await DemoAdministrator();
        var firstAssignment = (await service.GetLookupsAsync()).Assignments.First().Id;
        var linked = (await service.GetRecordAsync<TeachingAssignment>(firstAssignment)).TeacherId;
        await Assert.ThrowsAsync<SchoolException>(() => service.DeleteTeacherAsync(linked));
        await service.SaveTeacherAsync(new Teacher { FirstName = "Nərmin", LastName = "Testli", Email = "qa@example.org" });
        var id = Assert.Single(await service.SearchAsync("Testli")).Id;
        var row = await service.GetRecordAsync<Teacher>(id);
        row.Specialization = "Rəsm";
        await service.SaveTeacherAsync(row);
        Assert.Equal("Rəsm", (await service.GetRecordAsync<Teacher>(id)).Specialization);
        session.Logout();
        await service.LoginAsync("muellim", "EduTeacher!2026");
        await Assert.ThrowsAsync<SchoolException>(() => service.DeleteTeacherAsync(id));
        session.Logout();
        await service.LoginAsync("admin", "EduAdmin!2026");
        await service.DeleteTeacherAsync(id);
        Assert.Empty(await service.SearchAsync("Testli"));
        Assert.Equal(linked, (await service.GetRecordAsync<Teacher>(linked)).Id);
    }

    [Fact]
    public async Task LoansCanOnlyBeExtendedWhileActive()
    {
        await DemoAdministrator();
        var loan = (await service.GetTableAsync(Module.Loans, new(Overdue: true))).Rows.First();
        await service.ExtendLoanAsync(loan.Id, Today.AddDays(30));
        await Assert.ThrowsAsync<SchoolException>(() => service.ExtendLoanAsync(loan.Id, Today.AddDays(10)));
        await service.ReturnAsync(loan.Id);
        await Assert.ThrowsAsync<SchoolException>(() => service.ExtendLoanAsync(loan.Id, Today.AddDays(60)));
        Assert.DoesNotContain((await service.GetTableAsync(Module.Loans, new(Overdue: true))).Rows, x => x.Id == loan.Id);
    }

    [Fact]
    public async Task BrandedReportContainsFiltersAndExportFailsOnReadOnlyDestination()
    {
        using var report = new MemoryStream();
        ReportExport.Excel(report, ["Şagird", "Bal"], [["Əli", 90]], ["EduManager", "Məktəb", "1 qeyd", "Sinif 7"]);
        report.Position = 0;
        using var workbook = new XLWorkbook(report);
        Assert.Equal("Sinif 7", workbook.Worksheet(1).Cell("A4").GetString());
        Assert.Equal(90, workbook.Worksheet(1).Cell("B6").GetValue<int>());
        using var readOnly = new MemoryStream([], writable: false);
        await Assert.ThrowsAsync<ArgumentException>(() => ReportExport.CsvAsync(readOnly, ["Ad"], [["Əli"]]));
    }
}
