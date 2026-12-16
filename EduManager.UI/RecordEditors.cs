using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal static class RecordEditors
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public static async Task<bool> EditAsync(IWin32Window owner, SchoolService service, Module module, int id, Filter filter)
    {
        var lists = await service.GetLookupsAsync();
        using var form = new EditDialog(id == 0 ? "Add" : "Edit");
        form.Text = Ui.T(module.ToString()) + "   ·   " + form.Text;
        switch (module)
        {
            case Module.Students: Student(form, service, await Get<Student>(service, id), lists); break;
            case Module.Teachers: Teacher(form, service, await Get<Teacher>(service, id)); break;
            case Module.Classes: Class(form, service, await Get<SchoolClass>(service, id), lists); break;
            case Module.Subjects: Subject(form, service, await Get<Subject>(service, id)); break;
            case Module.Assignments: Assignment(form, service, await Get<TeachingAssignment>(service, id), lists); break;
            case Module.Grades: Grade(form, service, await Get<Grade>(service, id), lists, filter); break;
            case Module.Timetable: Lesson(form, service, await Get<Lesson>(service, id), lists, filter); break;
            case Module.Books: Book(form, service, await Get<Book>(service, id)); break;
            case Module.Announcements: Announcement(form, service, await Get<Announcement>(service, id), lists); break;
            case Module.Accounts:
                Account(form, service, lists, id == 0 ? new(0, "", Role.Administrator, true, null, null, "") :
                    await service.GetAccountAsync(id));
                break;
            default: return false;
        }
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    public static async Task<bool> NewLinkedAccountAsync(IWin32Window owner, SchoolService service, Role role, int id)
    {
        var lists = await service.GetLookupsAsync();
        using var form = new EditDialog(role == Role.Teacher ? "TeacherAccount" : "StudentAccount");
        Account(form, service, lists, new(0, "", role, true, role == Role.Teacher ? id : null, role == Role.Student ? id : null, ""));
        form.Enable("Role", false);
        form.Enable("Teacher", false);
        form.Enable("Student", false);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    public static async Task<bool> BorrowAsync(IWin32Window owner, SchoolService service, Filter filter)
    {
        var lists = await service.GetLookupsAsync();
        using var form = new EditDialog("Borrow") { ClientSize = new Size(530, 310) };
        form.Options("Book", lists.Books, filter.BookId);
        form.Options("Student", lists.Students.Select(x => new Choice(x.Id, x.Label)), filter.StudentId);
        form.Date("DueOn", Today.AddDays(14));
        form.Submit = () => service.BorrowAsync(form.Id("Book"), form.Id("Student"), form.Day("DueOn"));
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private static Task<T> Get<T>(SchoolService service, int id) where T : Record, new() =>
        id == 0 ? Task.FromResult(new T()) : service.GetRecordAsync<T>(id);

    private static void Student(EditDialog form, SchoolService service, Student row, Lookups lists)
    {
        form.Section("Personal");
        Person(form, row);
        form.Section("EnrollmentInfo");
        form.AddText("RegistrationNumber", row.RegistrationNumber ?? "");
        form.Options("Class", lists.Classes, row.ClassId);
        form.Date("BirthDate", row.Id == 0 ? Today.AddYears(-12) : row.BirthDate);
        form.Enumeration("Gender", row.Id == 0 ? Gender.Unspecified : row.Gender);
        form.Section("Guardian");
        form.AddText("Guardian", row.Guardian);
        form.AddText("GuardianPhone", row.GuardianPhone);
        form.AddText("Address", row.Address, lines: 2);
        form.Date("EnrolledOn", row.Id == 0 ? Today : row.EnrolledOn);
        form.AddText("Notes", row.Notes ?? "", lines: 3);
        byte[]? photo = row.Photo;
        var image = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom, MaximumSize = new Size(120, 78), Height = 78 };
        image.Disposed += (_, _) => image.Image?.Dispose();
        if (photo != null) image.Image = ReadImage(photo);
        var buttons = Ui.Flow();
        var select = Ui.Button(Ui.T("Browse"));
        var remove = Ui.Button(Ui.T("RemovePhoto"));
        buttons.Controls.Add(select);
        buttons.Controls.Add(remove);
        form.Note(Ui.T("Photo"));
        form.Embed(image);
        form.Embed(buttons);
        select.Click += async (_, _) =>
        {
            using var file = new OpenFileDialog { Filter = "PNG / JPEG / BMP|*.png;*.jpg;*.jpeg;*.bmp", CheckFileExists = true };
            if (file.ShowDialog(form) != DialogResult.OK) return;
            select.Enabled = false;
            try
            {
                if (new FileInfo(file.FileName).Length > 2_000_000 || !File.Exists(file.FileName))
                    throw new SchoolException(Ui.Az("InvalidImage"), Ui.En("InvalidImage"));
                var data = await File.ReadAllBytesAsync(file.FileName);
                if (form.IsDisposed) return;
                var bitmap = ReadImage(data);
                image.Image?.Dispose();
                image.Image = bitmap;
                photo = data;
                form.Changed();
            }
            catch (Exception error) { if (!form.IsDisposed) Ui.Error(form, error); }
            finally { if (!select.IsDisposed) select.Enabled = true; }
        };
        remove.Click += (_, _) =>
        {
            photo = null;
            form.Changed();
            image.Image?.Dispose();
            image.Image = null;
        };
        form.Submit = () => service.SaveStudentAsync(new Student
        {
            Id = row.Id, FirstName = form.Value("FirstName"), LastName = form.Value("LastName"), Phone = form.Value("Phone"),
            Active = form.Checked("Active"), ClassId = form.Id("Class"), BirthDate = form.Day("BirthDate"), Gender = form.Selected<Gender>("Gender"),
            Guardian = form.Value("Guardian"), GuardianPhone = form.Value("GuardianPhone"), Address = form.Value("Address"),
            RegistrationNumber = form.Value("RegistrationNumber"), Notes = form.Value("Notes"),
            EnrolledOn = form.Day("EnrolledOn"), Photo = photo
        });
    }

    internal static Bitmap ReadImage(byte[] bytes)
    {
        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var original = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
            var format = original.RawFormat.Guid;
            if (format != System.Drawing.Imaging.ImageFormat.Png.Guid && format != System.Drawing.Imaging.ImageFormat.Jpeg.Guid &&
                format != System.Drawing.Imaging.ImageFormat.Bmp.Guid) throw new ArgumentException();
            if (original.Width > 2600 || original.Height > 2600)
                throw new ArgumentException();
            return new Bitmap(original);
        }
        catch (Exception ex) when (ex is ArgumentException or OutOfMemoryException or System.Runtime.InteropServices.ExternalException)
        {
            throw new SchoolException(Ui.Az("InvalidImage"), Ui.En("InvalidImage"));
        }
    }

    private static void Teacher(EditDialog form, SchoolService service, Teacher row)
    {
        Person(form, row);
        form.AddText("Email", row.Email);
        form.AddText("Specialization", row.Specialization ?? "");
        form.Date("EmployedOn", row.EmployedOn ?? default, optional: true);
        form.Submit = () => service.SaveTeacherAsync(new Teacher { Id = row.Id, FirstName = form.Value("FirstName"),
            LastName = form.Value("LastName"), Phone = form.Value("Phone"), Active = form.Checked("Active"), Email = form.Value("Email"),
            Specialization = form.Value("Specialization"), EmployedOn = form.OptionalDay("EmployedOn") });
    }

    private static void Person(EditDialog form, Person row)
    {
        form.AddText("FirstName", row.FirstName);
        form.AddText("LastName", row.LastName);
        form.AddText("Phone", row.Phone);
        form.Check("Active", row.Active);
    }

    private static void Class(EditDialog form, SchoolService service, SchoolClass row, Lookups lists)
    {
        form.AddText("Class", row.Name);
        form.Number("AcademicYear", row.Id == 0 ? (Today.Month >= 9 ? Today.Year : Today.Year - 1) : row.AcademicYear, 2000, 2100);
        form.Number("Capacity", row.Id == 0 ? 25 : row.Capacity, 1, 100);
        form.Options("Supervisor", lists.Teachers, row.SupervisorId, optional: true);
        form.Submit = () => service.SaveClassAsync(new SchoolClass { Id = row.Id, Name = form.Value("Class"),
            AcademicYear = form.Int("AcademicYear"), Capacity = form.Int("Capacity"), SupervisorId = Optional(form, "Supervisor") });
    }

    private static void Subject(EditDialog form, SchoolService service, Subject row)
    {
        form.AddText("Code", row.Code);
        form.AddText("Subject", row.Name);
        form.Submit = () => service.SaveSubjectAsync(new Subject { Id = row.Id, Code = form.Value("Code"), Name = form.Value("Subject") });
    }

    private static void Assignment(EditDialog form, SchoolService service, TeachingAssignment row, Lookups lists)
    {
        form.Options("Class", lists.Classes, row.ClassId);
        form.Options("Subject", lists.Subjects, row.SubjectId);
        form.Options("Teacher", lists.Teachers, row.TeacherId);
        form.Submit = () => service.SaveAssignmentAsync(new TeachingAssignment { Id = row.Id, ClassId = form.Id("Class"),
            SubjectId = form.Id("Subject"), TeacherId = form.Id("Teacher") });
    }

    private static void Grade(EditDialog form, SchoolService service, Grade row, Lookups lists, Filter filter)
    {
        var selected = row.Id != 0 ? row.AssignmentId : filter.AssignmentId ?? lists.Assignments
            .FirstOrDefault(x => (filter.ClassId == null || x.ClassId == filter.ClassId) &&
                (filter.SubjectId == null || x.SubjectId == filter.SubjectId))?.Id;
        form.Options("Assignment", lists.Assignments.Select(x => new Choice(x.Id, x.Label)), selected);
        form.Options("Student", [], null);
        void Students(int? id)
        {
            var assignment = lists.Assignments.FirstOrDefault(x => x.Id == form.Selection("Assignment"));
            form.SetOptions("Student", lists.Students.Where(x => x.ClassId == assignment?.ClassId ||
                (row.Id != 0 && x.Id == row.StudentId && assignment?.Id == row.AssignmentId))
                .Select(x => new Choice(x.Id, x.Label)), id, optional: true);
        }
        Students(row.Id == 0 ? filter.StudentId : row.StudentId);
        form.OnChange("Assignment", () => Students(null));
        form.Date("Date", row.Id == 0 ? Today : row.Date);
        form.Enumeration("Assessment", row.Type);
        form.AddText("AssessmentTitle", row.Title ?? "");
        form.Number("Score", row.Score, 0, 100);
        form.AddText("Notes", row.Notes ?? "", lines: 3);
        form.Submit = () => service.SaveGradeAsync(new Grade { Id = row.Id, AssignmentId = form.Id("Assignment"),
            StudentId = form.Id("Student"), Date = form.Day("Date"), Type = form.Selected<AssessmentType>("Assessment"), Score = form.Int("Score"),
            Title = form.Value("AssessmentTitle"), Notes = form.Value("Notes") });
    }

    private static void Lesson(EditDialog form, SchoolService service, Lesson row, Lookups lists, Filter filter)
    {
        form.Options("Assignment", lists.Assignments.Select(x => new Choice(x.Id, x.Label)), row.Id != 0 ? row.AssignmentId : filter.AssignmentId);
        form.Options("Day", Enumerable.Range(1, 5).Select(x => new Choice(x, Ui.T(((DayOfWeek)x).ToString()))), row.Day);
        form.Time("Start", row.Id == 0 ? 540 : row.StartMinute);
        form.Number("Duration", row.Id == 0 ? 45 : row.Duration, 5, 240);
        form.AddText("Classroom", row.Classroom);
        form.Submit = () => service.SaveLessonAsync(new Lesson { Id = row.Id, AssignmentId = form.Id("Assignment"),
            Day = form.Id("Day"), StartMinute = form.Minute("Start"), Duration = form.Int("Duration"), Classroom = form.Value("Classroom") });
    }

    private static void Book(EditDialog form, SchoolService service, Book row)
    {
        form.AddText("BookTitle", row.Title);
        form.AddText("Author", row.Author);
        form.AddText("ISBN", row.Isbn);
        form.AddText("Category", row.Category);
        form.AddText("PublicationYear", row.PublicationYear?.ToString() ?? "");
        form.Number("TotalCopies", row.Id == 0 ? 1 : row.TotalCopies, 1, 10000);
        form.Submit = () => service.SaveBookAsync(new Book { Id = row.Id, Title = form.Value("BookTitle"),
            Archived = row.Archived, PublicationYear = string.IsNullOrWhiteSpace(form.Value("PublicationYear")) ? null : int.TryParse(form.Value("PublicationYear"), out var year) ? year : -1,
            Author = form.Value("Author"), Isbn = form.Value("ISBN"), Category = form.Value("Category"), TotalCopies = form.Int("TotalCopies") });
    }

    private static void Announcement(EditDialog form, SchoolService service, Announcement row, Lookups lists)
    {
        form.AddText("Title", row.Title);
        form.AddText("Body", row.Body, lines: 4);
        form.Date("PublishedOn", row.Id == 0 ? Today : row.PublishedOn);
        form.Date("ExpiresOn", row.ExpiresOn ?? default, optional: true);
        form.Enumeration("Audience", row.Audience);
        form.Options("Class", lists.Classes, row.ClassId, optional: true);
        form.Enumeration("Priority", row.Priority);
        form.Check("Active", row.Active);
        form.Submit = () => service.SaveAnnouncementAsync(new Announcement { Id = row.Id, Title = form.Value("Title"),
            Body = form.Value("Body"), PublishedOn = form.Day("PublishedOn"), Audience = form.Selected<Audience>("Audience"),
            ClassId = Optional(form, "Class"), ExpiresOn = form.OptionalDay("ExpiresOn"),
            Priority = form.Selected<Priority>("Priority"), Active = form.Checked("Active") });
    }

    private static void Account(EditDialog form, SchoolService service, Lookups lists, AccountEdit row)
    {
        var passwordKey = row.Id == 0 ? "Password" : "PasswordOptional";
        form.AddText("Username", row.Username);
        form.Enumeration("Role", row.Role);
        form.Options("Teacher", lists.Teachers, row.TeacherId, optional: true);
        form.Options("Student", lists.Students.Select(x => new Choice(x.Id, x.Label)), row.StudentId, optional: true);
        form.AddText(passwordKey, "", secret: true);
        form.Check("Active", row.Active);
        void RefreshRole()
        {
            var role = form.Selected<Role>("Role");
            form.Enable("Teacher", role == Role.Teacher);
            form.Enable("Student", role == Role.Student);
        }
        form.OnChange("Role", RefreshRole);
        RefreshRole();
        form.Submit = () => service.SaveAccountAsync(new(row.Id, form.Value("Username"), form.Selected<Role>("Role"),
            form.Checked("Active"), Optional(form, "Teacher"), Optional(form, "Student"), form.Value(passwordKey)));
    }

    private static int? Optional(EditDialog form, string key) => form.Selection(key) is > 0 and int value ? value : null;
}
