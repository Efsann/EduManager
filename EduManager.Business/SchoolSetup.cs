using EduManager.DataAccess;
using EduManager.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduManager.Business;

public sealed class SchoolSetup(ISchoolStore store, TimeProvider clock)
{
    public async Task<(string Language, bool Dark)?> DefaultAppearanceAsync()
    {
        await using var work = store.Open();
        var row = await work.Set<SchoolProfile>().Read().Select(x => new { x.Language, x.Dark }).FirstOrDefaultAsync();
        return row == null ? null : (row.Language, row.Dark);
    }

    public async Task<bool> HasAccountsAsync()
    {
        await using var work = store.Open();
        return await work.Set<User>().Read().AnyAsync();
    }

    public async Task InitializeAsync(bool demo, string? administratorPassword = null)
    {
        await using var work = store.Open();
        await using var transaction = await work.BeginWriteAsync();
        if (await work.Set<User>().Read().AnyAsync())
        {
            await transaction.CommitAsync();
            return;
        }
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        if (demo)
        {
            if (await work.Set<Student>().Read().AnyAsync() || await work.Set<Teacher>().Read().AnyAsync() ||
                await work.Set<SchoolClass>().Read().AnyAsync() || await work.Set<Subject>().Read().AnyAsync() ||
                await work.Set<Book>().Read().AnyAsync() || await work.Set<Announcement>().Read().AnyAsync() ||
                await work.Set<SchoolEvent>().Read().AnyAsync() || await work.Set<SchoolProfile>().Read().AnyAsync() ||
                await work.Set<ApplicationSetting>().Read().AnyAsync())
                throw new SchoolException("Nümayiş məlumatları yalnız boş bazaya əlavə edilə bilər.", "Demo data requires an empty school database.");
            AddDemo(work, today);
        }
        else
        {
            if (administratorPassword is null) throw new ArgumentNullException(nameof(administratorPassword));
            Passwords.Validate(administratorPassword);
            work.Set<User>().Add(new User { Username = "admin", PasswordHash = await Task.Run(() => Passwords.Hash(administratorPassword)) });
        }
        await work.SaveAsync();
        await transaction.CommitAsync();
    }

    private static void AddDemo(ISchoolWork work, DateOnly date)
    {
        string[] firstNames = ["Aylin", "Murad", "Nərmin", "Əli", "Fidan", "Cavid", "Zəhra", "Orxan",
            "Leyla", "Rəvan", "Aysu", "Elvin", "Zeynəb", "Kənan", "Səbinə", "Tural"];
        string[] lastNames = ["Məmmədov", "Həsənli", "Əliyev", "Quliyev", "İsmayılzadə", "Mustafayev", "Rzayev",
            "Abbaslı", "Kərimov", "Süleymanlı", "Cəfərov", "Vəliyev", "Mirzəyeva", "Rəhimli"];
        var teachers = Enumerable.Range(0, 16).Select(i => new Teacher
        {
            FirstName = firstNames[(i + 6) % firstNames.Length], LastName = lastNames[i % lastNames.Length], EmployedOn = date.AddYears(-2 - i),
            Specialization = new[] { "Dil və ədəbiyyat", "Riyaziyyat", "Təbiət elmləri", "İnformatika" }[i % 4],
            Email = $"muellim{i + 1:00}@example.com", Phone = $"+994 00 200 {i + 1:00} 01"
        }).ToArray();
        string[] names = ["5A", "5B", "6A", "6B", "7A", "7B", "8A", "8B", "9A", "9B"];
        var year = date.Month >= 9 ? date.Year : date.Year - 1;
        var classes = names.Select((name, i) => new SchoolClass { Name = name, AcademicYear = year,
            Capacity = 26, Supervisor = teachers[i] }).ToArray();
        string[] subjectNames = ["Azərbaycan dili", "Riyaziyyat", "İngilis dili", "İnformatika", "Azərbaycan tarixi",
            "Coğrafiya", "Biologiya", "Fizika", "Musiqi", "Təsviri incəsənət", "Ədəbiyyat", "Kimya"];
        string[] subjectCodes = ["AZD", "RIY", "ING", "INF", "ART", "COG", "BIO", "FIZ", "MUS", "TES", "EDB", "KIM"];
        var subjects = subjectNames.Select((name, i) => new Subject { Name = name, Code = subjectCodes[i] }).ToArray();

        foreach (var teacher in teachers) work.Set<Teacher>().Add(teacher);
        foreach (var schoolClass in classes) work.Set<SchoolClass>().Add(schoolClass);
        foreach (var subject in subjects) work.Set<Subject>().Add(subject);

        var students = new List<Student>();
        var duties = new List<TeachingAssignment>();
        for (var c = 0; c < classes.Length; c++)
        {
            var assignments = new List<TeachingAssignment>();
            for (var period = 0; period < 12; period++)
            {
                var subjectIndex = (c + period) % 12;
                var assignment = new TeachingAssignment { Class = classes[c], Subject = subjects[subjectIndex], Teacher = teachers[subjectIndex < 4 && c >= 5 ? 12 + subjectIndex : subjectIndex] };
                work.Set<TeachingAssignment>().Add(assignment);
                assignments.Add(assignment);
                duties.Add(assignment);
                for (var slot = period; slot < 25; slot += 12)
                    work.Set<Lesson>().Add(new Lesson { Assignment = assignment, Day = slot / 5 + 1,
                        StartMinute = new[] { 540, 595, 650, 715, 770 }[slot % 5], Duration = 45, Classroom = $"K-{101 + c}" });
            }

            for (var s = 0; s < 12; s++)
            {
                var index = c * 12 + s;
                var student = new Student
                {
                    RegistrationNumber = $"EM-{index + 1:00000}",
                    FirstName = firstNames[index % firstNames.Length], LastName = lastNames[(index + index / firstNames.Length) % lastNames.Length],
                    Gender = index % 2 == 0 ? Gender.Female : Gender.Male,
                    Class = classes[c], BirthDate = new DateOnly(year - 10 - c / 2, (s + c) % 12 + 1, 10 + s),
                    EnrolledOn = date.AddDays(-85 - ((index * 17) % 160)), Guardian = firstNames[(index + 5) % firstNames.Length] + " " + lastNames[index % lastNames.Length],
                    GuardianPhone = $"+994 00 100 {index + 1:00} 01", Phone = $"+994 00 101 {index + 1:00} 01",
                    Address = $"Bakı, Nümunə küçəsi, ev {index + 1}"
                };
                for (var mark = 0; mark < 9; mark++)
                    work.Set<Grade>().Add(new Grade { Student = student, Assignment = assignments[mark],
                        Date = Later(student.EnrolledOn, date.AddDays(-45 + mark * 5)), Type = (AssessmentType)(mark % 4),
                        Title = $"Mövzu {mark + 1}", Score = Math.Clamp(40 + (index * 17 + mark * 3) % 61 + (index % 6), 0, 100) });

                for (var offset = 0; offset < 60; offset++)
                {
                    var day = date.AddDays(-offset);
                    if (day < student.EnrolledOn || (day != date && day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)) continue;
                    var lesson = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 0 : ((int)day.DayOfWeek - 1) * 5 % 12;
                    var status = (index + offset * 3 + offset / 7) % (16 + offset % 7);
                    if (index % 29 == 0 && offset % 3 == 1) status = 0;
                    work.Set<Attendance>().Add(new Attendance { Student = student, Assignment = assignments[lesson], Date = day,
                        Status = status == 0 ? AttendanceStatus.Absent : status < 3 ? AttendanceStatus.Late :
                            status == 3 ? AttendanceStatus.Excused : AttendanceStatus.Present });
                }
                students.Add(student);
            }
        }

        (string Title, string Author, string Isbn, string Category)[] bookData =
        [
            ("İnformatika dünyası", "Aysel Nəsirli", "978995200101", "Texnologiya"),
            ("Riyazi tapmacalar", "Tural Hüseynli", "978995200102", "Riyaziyyat"),
            ("Bakı hekayələri", "Leyla Abbasova", "978995200103", "Bədii ədəbiyyat"),
            ("Təbiət gündəliyi", "Fidan Məlikova", "978995200104", "Elmi ədəbiyyat"),
            ("Gənc ixtiraçı", "Cavid Məmmədli", "978995200105", "Texnologiya"),
            ("Məktəb səhnəsi", "Zəhra Qasımova", "978995200106", "İncəsənət")
        ];
        string[] topics = ["Qafqazın təbiəti", "Elm və həyat", "Ulduz xəritəsi", "Dəniz səyahəti", "Riyaziyyat klubu",
            "Köhnə şəhər", "Robototexnika", "Dünya nağılları", "Xəzərin sahilində", "Uşaqlar üçün kimya", "Şeir dəftəri", "Məntiq oyunları"];
        var catalog = bookData.ToList();
        for (var i = 0; i < 54; i++)
            catalog.Add(($"{topics[i % topics.Length]} · {i / topics.Length + 1}", firstNames[i % 16] + " " + lastNames[i % 14],
                $"9789952{20000 + i}", bookData[i % 6].Category));
        for (var i = 0; i < catalog.Count; i++)
        {
            var (title, author, prefix, category) = catalog[i];
            var check = (10 - prefix.Select((c, n) => (c - '0') * (n % 2 == 0 ? 1 : 3)).Sum() % 10) % 10;
            var book = new Book { Title = title, Author = author, Isbn = prefix + check, Category = category,
                PublicationYear = year - i % 18, TotalCopies = 4 + i % 6, AvailableCopies = 4 + i % 6 };
            work.Set<Book>().Add(book);
            if (i < 26)
            {
                if (i < 20) book.AvailableCopies--;
                work.Set<BookLoan>().Add(new BookLoan { Book = book, Student = students[i * 3],
                    BorrowedOn = date.AddDays(-15), DueOn = date.AddDays(i - 4), ReturnedOn = i >= 20 ? date.AddDays(-2) : null });
            }
        }

        for (var i = 0; i < classes.Length; i++)
        {
            var assignment = duties[i * 12];
            work.Set<Coursework>().Add(new() { Kind = WorkKind.Exam, Assignment = assignment, Title = "Yarımillik imtahan · " + assignment.Subject.Name,
                Date = date.AddDays(2 + i), StartMinute = 870, Duration = 60, Classroom = $"K-{101 + i}", Maximum = 50,
                Description = "İlk beş mövzunu təkrar edin." });
            work.Set<Coursework>().Add(new() { Kind = WorkKind.Homework, Assignment = assignment, Title = "Mövzu üzrə çalışmalar",
                Description = "Dərslikdəki 4–8-ci çalışmaları dəftərdə həll edin.", Date = date.AddDays(1 + i % 5), Maximum = 20 });
            work.Set<Coursework>().Add(new() { Kind = WorkKind.Homework, Assignment = assignment, Title = "Fərdi araşdırma",
                Description = "Nəticələri dərsdə təqdim edin.", Date = date.AddDays(-1), Maximum = 10 });
        }
        foreach (var (title, days, category) in new[] { ("Elm sərgisi", 3, EventCategory.SchoolEvent), ("Valideyn iclası", 7, EventCategory.Meeting),
            ("Kitab müzakirəsi", 11, EventCategory.AcademicActivity), ("Məktəb olimpiadası", 0, EventCategory.Examination) })
            work.Set<SchoolEvent>().Add(new() { Title = title, Start = date.AddDays(days), End = date.AddDays(days), Category = category,
                Audience = Audience.Everyone, Description = "Məktəbin akt zalı, saat 14:00." });
        work.Set<SchoolProfile>().Add(new() { Year = year, Term = date.Month is >= 2 and < 9 ? 2 : 1,
            Address = "Bakı, Nümunə küçəsi 12", Contact = "mekteb@example.com", ReportHeader = "Tədris şöbəsi" });

        var administrator = new User { Username = "admin", PasswordHash = "pbkdf2-sha256$600000$JGQwIZSbVT7754jAC+/tJg==$Tgx7vm6Lrm2rJF3+pCf3z9xtdeg/bC2NqxKcosxO1iA=" };
        work.Set<User>().Add(administrator);
        foreach (var announcement in new Announcement[]
        {
            new() { Title = "Məktəb kitab sərgisi", Body = "Cümə günü 12:30-da kitabxanada yerli müəlliflərin kitabları təqdim ediləcək.",
                PublishedOn = date.AddDays(-2), Audience = Audience.Everyone },
            new() { Title = "Müəllimlər üçün metodiki görüş", Body = "Çərşənbə axşamı K-101 kabinetində elektron jurnal müzakirə olunacaq.",
                PublishedOn = date.AddDays(-1), Audience = Audience.Teachers, Priority = Priority.Important },
            new() { Title = "Şagird layihələrinin qəbulu", Body = "Layihənizi cümə axşamına qədər sinif rəhbərinə təqdim edin.",
                PublishedOn = date, Audience = Audience.Students, Priority = Priority.Important },
            new() { Title = "Aylıq inzibati hesabat", Body = "Ayın sonunadək sinif statistikasını və kitabxana hesabatını hazırlayın.",
                PublishedOn = date, Audience = Audience.Administrators }
        })
        {
            announcement.Author = administrator;
            work.Set<Announcement>().Add(announcement);
        }

        work.Set<ApplicationSetting>().Add(new() { Key = "SchoolName", Value = "Xəzər Nümunə Məktəbi" });

        work.Set<User>().Add(new() { Username = "muellim", Role = Role.Teacher, Teacher = teachers[0], PasswordHash = "pbkdf2-sha256$600000$WTT9tT1MeITCqZ2enfqcxA==$jN63bs6i2MWws5y00frbpQecbtFeJzy7qAevMCTEAhc=" });
        work.Set<User>().Add(new() { Username = "sagird", Role = Role.Student, Student = students[0], PasswordHash = "pbkdf2-sha256$600000$GsrHaErPuQ0IBF5ExQwzKg==$7tkLzcbd8Lj7PR9VV1LeejuV8rzjOSUDRGIZmbNgUFY=" });
    }

    private static DateOnly Later(DateOnly first, DateOnly second) => first > second ? first : second;
}
