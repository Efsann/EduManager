using EduManager.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduManager.DataAccess;

public sealed class SchoolDbContext(DbContextOptions<SchoolDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        var users = Table<User>(model, "Users");
        users.Property(x => x.Username).HasMaxLength(64);
        users.Property(x => x.PasswordHash).HasMaxLength(200);
        users.HasIndex(x => x.Username).IsUnique();
        users.HasIndex(x => x.TeacherId).IsUnique().HasFilter("[TeacherId] IS NOT NULL");
        users.HasIndex(x => x.StudentId).IsUnique().HasFilter("[StudentId] IS NOT NULL");
        users.HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId);
        users.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId);
        users.ToTable(t => t.HasCheckConstraint("CK_Users_RoleLink",
            "([Role] = 0 AND [TeacherId] IS NULL AND [StudentId] IS NULL) OR " +
            "([Role] = 1 AND [TeacherId] IS NOT NULL AND [StudentId] IS NULL) OR " +
            "([Role] = 2 AND [StudentId] IS NOT NULL AND [TeacherId] IS NULL)"));

        var students = Table<Student>(model, "Students");
        Person(students);
        students.Property(x => x.Guardian).HasMaxLength(120);
        students.Property(x => x.GuardianPhone).HasMaxLength(25);
        students.Property(x => x.Address).HasMaxLength(250);
        students.HasIndex(x => new { x.ClassId, x.Active });
        students.HasIndex(x => new { x.LastName, x.FirstName });
        students.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Students_Dates", "[BirthDate] < [EnrolledOn]");
            t.HasCheckConstraint("CK_Students_Gender", "[Gender] BETWEEN 0 AND 2");
        });

        var teachers = Table<Teacher>(model, "Teachers");
        Person(teachers);
        teachers.Property(x => x.Email).HasMaxLength(150);
        teachers.HasIndex(x => x.Email).IsUnique();

        var classes = Table<SchoolClass>(model, "Classes");
        classes.Property(x => x.Name).HasMaxLength(40);
        classes.HasIndex(x => new { x.Name, x.AcademicYear }).IsUnique();
        classes.HasOne(x => x.Supervisor).WithMany().HasForeignKey(x => x.SupervisorId);
        classes.HasMany(x => x.Students).WithOne(x => x.Class).HasForeignKey(x => x.ClassId);
        classes.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Classes_Capacity", "[Capacity] BETWEEN 1 AND 100");
            t.HasCheckConstraint("CK_Classes_Year", "[AcademicYear] BETWEEN 2000 AND 2100");
        });

        var subjects = Table<Subject>(model, "Subjects");
        subjects.Property(x => x.Code).HasMaxLength(16);
        subjects.Property(x => x.Name).HasMaxLength(100);
        subjects.HasIndex(x => x.Code).IsUnique();
        subjects.HasIndex(x => x.Name).IsUnique();

        var assignments = Table<TeachingAssignment>(model, "TeachingAssignments");
        assignments.HasOne(x => x.Class).WithMany(x => x.Assignments).HasForeignKey(x => x.ClassId);
        assignments.HasIndex(x => new { x.ClassId, x.SubjectId }).IsUnique();

        var grades = Table<Grade>(model, "Grades");
        grades.HasIndex(x => new { x.StudentId, x.AssignmentId, x.Date, x.Type }).IsUnique().HasFilter("[CourseworkId] IS NULL");
        grades.HasIndex(x => new { x.AssignmentId, x.Date });
        grades.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Grades_Score", "[Score] BETWEEN 0 AND 100");
            t.HasCheckConstraint("CK_Grades_Type", "[Type] BETWEEN 0 AND 3");
        });

        var attendance = Table<Attendance>(model, "Attendance");
        attendance.HasIndex(x => new { x.StudentId, x.AssignmentId, x.Date }).IsUnique();
        attendance.HasIndex(x => new { x.AssignmentId, x.Date });
        attendance.HasIndex(x => x.Date);
        attendance.ToTable(t => t.HasCheckConstraint("CK_Attendance_Status", "[Status] BETWEEN 0 AND 3"));

        var lessons = Table<Lesson>(model, "Timetable");
        lessons.Property(x => x.Classroom).HasMaxLength(40);
        lessons.HasIndex(x => new { x.Day, x.StartMinute });
        lessons.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Timetable_Day", "[Day] BETWEEN 1 AND 5");
            t.HasCheckConstraint("CK_Timetable_Time", "[StartMinute] >= 0 AND [Duration] BETWEEN 5 AND 240 AND [StartMinute] + [Duration] <= 1440");
        });

        var books = Table<Book>(model, "Books");
        books.Property(x => x.Title).HasMaxLength(160);
        books.Property(x => x.Author).HasMaxLength(120);
        books.Property(x => x.Isbn).HasMaxLength(13);
        books.Property(x => x.Category).HasMaxLength(60);
        books.HasIndex(x => x.Isbn).IsUnique();
        books.ToTable(t => t.HasCheckConstraint("CK_Books_Copies", "[TotalCopies] BETWEEN 1 AND 10000 AND [AvailableCopies] BETWEEN 0 AND [TotalCopies]"));

        var loans = Table<BookLoan>(model, "BookLoans");
        loans.HasIndex(x => new { x.ReturnedOn, x.DueOn });
        loans.HasIndex(x => new { x.StudentId, x.BookId }).IsUnique().HasFilter("[ReturnedOn] IS NULL");
        loans.ToTable(t => t.HasCheckConstraint("CK_BookLoans_Dates",
            "[DueOn] > [BorrowedOn] AND ([ReturnedOn] IS NULL OR [ReturnedOn] >= [BorrowedOn])"));

        var announcements = Table<Announcement>(model, "Announcements");
        announcements.Property(x => x.Title).HasMaxLength(130);
        announcements.Property(x => x.Body).HasMaxLength(2500);
        announcements.HasIndex(x => new { x.Active, x.PublishedOn, x.Audience });
        announcements.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Announcements_Audience", "[Audience] BETWEEN 0 AND 3");
            t.HasCheckConstraint("CK_Announcements_Priority", "[Priority] BETWEEN 0 AND 2");
        });

        var audit = Table<AuditLog>(model, "AuditLogs");
        audit.Property(x => x.Action).HasMaxLength(40);
        audit.Property(x => x.Entity).HasMaxLength(40);
        audit.HasIndex(x => x.UtcTime);

        var settings = Table<ApplicationSetting>(model, "ApplicationSettings");
        settings.Property(x => x.Key).HasMaxLength(80);
        settings.Property(x => x.Value).HasMaxLength(500);
        settings.HasIndex(x => x.Key).IsUnique();

        students.Property(x => x.RegistrationNumber).HasMaxLength(30);
        students.HasIndex(x => x.RegistrationNumber).IsUnique().HasFilter("[RegistrationNumber] IS NOT NULL");
        students.Property(x => x.Notes).HasMaxLength(2000);
        teachers.Property(x => x.Specialization).HasMaxLength(120);
        grades.Property(x => x.Notes).HasMaxLength(500);
        grades.Property(x => x.Title).HasMaxLength(130);
        grades.HasIndex(x => new { x.StudentId, x.CourseworkId }).IsUnique().HasFilter("[CourseworkId] IS NOT NULL");
        attendance.Property(x => x.Notes).HasMaxLength(500);
        announcements.ToTable(t => t.HasCheckConstraint("CK_Notice_Expiry", "[ExpiresOn] IS NULL OR [ExpiresOn] >= [PublishedOn]"));

        var tasks = Table<Coursework>(model, "Coursework");
        tasks.Property(x => x.Title).HasMaxLength(130);
        tasks.Property(x => x.Description).HasMaxLength(2500);
        tasks.Property(x => x.Classroom).HasMaxLength(40);
        tasks.Property(x => x.FileName).HasMaxLength(150);
        tasks.HasIndex(x => new { x.AssignmentId, x.Kind, x.Date, x.Title }).IsUnique();
        tasks.HasIndex(x => new { x.Date, x.Cancelled });
        tasks.ToTable(t => t.HasCheckConstraint("CK_Work_Range",
            "[Maximum] BETWEEN 1 AND 1000 AND ([Kind] = 1 OR ([Kind] = 0 AND [StartMinute] >= 0 AND [Duration] BETWEEN 5 AND 240 AND [StartMinute] + [Duration] <= 1440))"));
        Table<Completion>(model, "Completions").HasIndex(x => new { x.StudentId, x.CourseworkId }).IsUnique();
        var events = Table<SchoolEvent>(model, "SchoolEvents");
        events.Property(x => x.Title).HasMaxLength(130);
        events.Property(x => x.Description).HasMaxLength(2500);
        events.HasIndex(x => new { x.Start, x.End });
        events.ToTable(t => t.HasCheckConstraint("CK_Event_Dates", "[Start] <= [End]"));
        var receipts = Table<ReadReceipt>(model, "ReadReceipts");
        receipts.Property(x => x.Key).HasMaxLength(120);
        receipts.HasIndex(x => new { x.UserId, x.Key }).IsUnique();
        var profile = Table<SchoolProfile>(model, "SchoolProfiles");
        profile.Property(x => x.Address).HasMaxLength(250);
        profile.Property(x => x.Contact).HasMaxLength(150);
        profile.Property(x => x.ReportHeader).HasMaxLength(200);
        profile.Property(x => x.Language).HasMaxLength(2);
        profile.ToTable(t => t.HasCheckConstraint("CK_School_Grades",
            "[Satisfactory] > 0 AND [Satisfactory] < [Good] AND [Good] < [Excellent] AND [Excellent] <= 100"));

        foreach (var foreignKey in model.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
    }

    private static EntityTypeBuilder<T> Table<T>(ModelBuilder model, string name) where T : Record
    {
        var entity = model.Entity<T>();
        entity.ToTable(name);
        entity.HasKey(x => x.Id);
        return entity;
    }

    private static void Person<T>(EntityTypeBuilder<T> entity) where T : Person
    {
        entity.Property(x => x.FirstName).HasMaxLength(60);
        entity.Property(x => x.LastName).HasMaxLength(60);
        entity.Property(x => x.Phone).HasMaxLength(25);
        entity.Ignore(x => x.FullName);
    }
}

public sealed class SchoolDesignFactory : IDesignTimeDbContextFactory<SchoolDbContext>
{
    public SchoolDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SchoolDbContext>().UseSqlServer(SqlSchool.DefaultConnection).Options);
}
