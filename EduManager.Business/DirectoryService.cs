using System.Net.Mail;
using EduManager.DataAccess;
using EduManager.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduManager.Business;

public sealed record AccountEdit(int Id, string Username, Role Role, bool Active, int? TeacherId, int? StudentId, string Password);

public sealed partial class SchoolService
{
    public Task SaveStudentAsync(Student input) => WriteAsync(input.Id == 0 ? "Created" : "Updated", "Student", async (work, _) =>
    {
        var schoolClass = await Require<SchoolClass>(work, input.ClassId);
        if (input.BirthDate < Today.AddYears(-100) || input.EnrolledOn > Today || input.BirthDate >= input.EnrolledOn)
            throw new SchoolException("Doğum və qəbul tarixlərini düzgün daxil edin.", "Enter valid birth and enrollment dates.");
        if (input.Photo?.Length > 2_000_000)
            throw new SchoolException("Şəkil 2 MB-dan böyük ola bilməz.", "The photo must be at most 2 MB.");
        Valid.Enum(input.Gender);
        if (input.Active && await work.Set<Student>().Read().CountAsync(s => s.ClassId == schoolClass.Id && s.Active && s.Id != input.Id) >= schoolClass.Capacity)
            throw new SchoolException("Sinifdə boş yer yoxdur.", "The class has reached capacity.");
        var row = await Edit<Student>(work, input.Id);
        if (row.Id != 0 && input.EnrolledOn > row.EnrolledOn &&
            (await work.Set<Grade>().Read().AnyAsync(g => g.StudentId == row.Id && g.Date < input.EnrolledOn) ||
             await work.Set<Attendance>().Read().AnyAsync(a => a.StudentId == row.Id && a.Date < input.EnrolledOn)))
            throw new SchoolException("Qəbul tarixi mövcud tədris tarixçəsindən sonrakı tarix ola bilməz.",
                "Enrollment cannot be dated after existing academic records.");
        var registration = Valid.Text(input.RegistrationNumber, 30, "Qeydiyyat nömrəsi", "Registration number", true).ToUpperInvariant();
        if (registration.Length > 0 && await work.Set<Student>().Read().AnyAsync(x => x.Id != input.Id && x.RegistrationNumber == registration))
            throw Duplicate();
        row.RegistrationNumber = registration.Length == 0 ? row.RegistrationNumber ?? $"S-{Guid.NewGuid():N}"[..12].ToUpperInvariant() : registration;
        row.Notes = Valid.Text(input.Notes, 2000, "Qeydlər", "Notes", true);
        SetPerson(row, input);
        row.BirthDate = input.BirthDate;
        row.EnrolledOn = input.EnrolledOn;
        row.Gender = input.Gender;
        row.Guardian = Valid.Text(input.Guardian, 120, "Valideyn / qəyyum", "Guardian");
        row.GuardianPhone = Valid.Phone(input.GuardianPhone, optional: false);
        row.Address = Valid.Text(input.Address, 250, "Ünvan", "Address");
        row.ClassId = schoolClass.Id;
        row.Photo = input.Photo;
        return row;
    }, adminOnly: true);

    public Task SaveTeacherAsync(Teacher input) => WriteAsync(input.Id == 0 ? "Created" : "Updated", "Teacher", async (work, _) =>
    {
        var email = Valid.Text(input.Email, 150, "E-poçt", "Email").ToLowerInvariant();
        if (!MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
            throw new SchoolException("E-poçt ünvanı düzgün deyil.", "Enter a valid email address.");
        if (await work.Set<Teacher>().Read().AnyAsync(x => x.Email == email && x.Id != input.Id))
            throw Duplicate();
        var row = await Edit<Teacher>(work, input.Id);
        SetPerson(row, input);
        if (input.EmployedOn > Today || input.EmployedOn?.Year < 1950) throw new SchoolException("İşə qəbul tarixini yoxlayın.", "Check the employment date.");
        row.Specialization = Valid.Text(input.Specialization, 120, "İxtisas", "Specialization", true);
        row.EmployedOn = input.EmployedOn;
        row.Email = email;
        return row;
    }, adminOnly: true);

    public Task SaveClassAsync(SchoolClass input) => WriteAsync(input.Id == 0 ? "Created" : "Updated", "Class", async (work, _) =>
    {
        if (input.Capacity is < 1 or > 100 || input.AcademicYear is < 2000 or > 2100)
            throw new SchoolException("Tutum 1–100, tədris ilinin başlanğıcı 2000–2100 olmalıdır.",
                "Capacity must be 1–100 and the academic year must start between 2000 and 2100.");
        if (input.SupervisorId is int id && !(await Require<Teacher>(work, id)).Active)
            throw Inactive();
        var name = Valid.Text(input.Name, 40, "Sinfin adı", "Class name").ToUpperInvariant();
        if (await work.Set<SchoolClass>().Read().AnyAsync(x => x.Name == name && x.AcademicYear == input.AcademicYear && x.Id != input.Id))
            throw Duplicate();
        if (await work.Set<Student>().Read().CountAsync(x => x.ClassId == input.Id && x.Active) > input.Capacity)
            throw new SchoolException("Tutum aktiv şagirdlərin sayından azdır.", "Capacity is below the number of active students.");
        var row = await Edit<SchoolClass>(work, input.Id);
        row.Name = name;
        row.Capacity = input.Capacity;
        row.AcademicYear = input.AcademicYear;
        row.SupervisorId = input.SupervisorId;
        return row;
    }, adminOnly: true);

    public Task SaveSubjectAsync(Subject input) => WriteAsync(input.Id == 0 ? "Created" : "Updated", "Subject", async (work, _) =>
    {
        var code = Valid.Text(input.Code, 16, "Fənn kodu", "Subject code").ToUpperInvariant();
        var name = Valid.Text(input.Name, 100, "Fənnin adı", "Subject name");
        var upperName = name.ToUpper();
        if (await work.Set<Subject>().Read().AnyAsync(x => (x.Code == code || x.Name == name || x.Name.ToUpper() == upperName) && x.Id != input.Id))
            throw Duplicate();
        var row = await Edit<Subject>(work, input.Id);
        row.Code = code;
        row.Name = name;
        return row;
    }, adminOnly: true);

    public Task SaveAssignmentAsync(TeachingAssignment input) => WriteAsync(input.Id == 0 ? "Created" : "Updated", "Assignment", async (work, _) =>
    {
        if (!(await Require<Teacher>(work, input.TeacherId)).Active)
            throw Inactive();
        await Require<SchoolClass>(work, input.ClassId);
        await Require<Subject>(work, input.SubjectId);
        if (await work.Set<TeachingAssignment>().Read().AnyAsync(x => x.ClassId == input.ClassId && x.SubjectId == input.SubjectId && x.Id != input.Id))
            throw Duplicate();
        var row = await Edit<TeachingAssignment>(work, input.Id);
        if (row.Id != 0 && (row.ClassId != input.ClassId || row.SubjectId != input.SubjectId || row.TeacherId != input.TeacherId))
        {
            if (await AssignmentHasHistory(work, row.Id))
                throw new SchoolException("Bu təyinatda qiymət, davamiyyət və ya dərs cədvəli var. Təyinatı dəyişmək mümkün deyil.",
                    "An assignment with grades, attendance or timetable entries cannot be reassigned.");
        }
        row.ClassId = input.ClassId;
        row.TeacherId = input.TeacherId;
        row.SubjectId = input.SubjectId;
        return row;
    }, adminOnly: true);

    public Task SaveAccountAsync(AccountEdit input) => WriteAsync(input.Id == 0 ? "Created" : "Updated", "Account", async (work, actor) =>
    {
        Valid.Enum(input.Role);
        var username = Valid.Username(input.Username);
        int? teacherId = input.Role == Role.Teacher ? input.TeacherId : null;
        int? studentId = input.Role == Role.Student ? input.StudentId : null;
        if (input.Role == Role.Teacher)
        {
            var teacher = await Require<Teacher>(work, teacherId ?? 0);
            if (input.Active && !teacher.Active) throw Inactive();
        }
        if (input.Role == Role.Student)
        {
            var student = await Require<Student>(work, studentId ?? 0);
            if (input.Active && !student.Active) throw Inactive();
        }
        if (await work.Set<User>().Read().AnyAsync(x => x.Id != input.Id &&
            (x.Username == username || (teacherId != null && x.TeacherId == teacherId) || (studentId != null && x.StudentId == studentId))))
            throw Duplicate();

        var row = await Edit<User>(work, input.Id);
        if (input.Id == actor.Id && (!input.Active || input.Role != Role.Administrator))
            throw new SchoolException("Cari administrator hesabını deaktiv etmək və ya rolunu dəyişmək olmaz.",
                "You cannot disable or change the role of your signed-in administrator account.");
        if (row.Id == 0 || input.Password.Length > 0)
        {
            Passwords.Validate(input.Password);
            row.PasswordHash = await Task.Run(() => Passwords.Hash(input.Password));
        }
        row.Username = username;
        row.Role = input.Role;
        row.Active = input.Active;
        row.TeacherId = teacherId;
        row.StudentId = studentId;
        if (row.Id != 0) row.SecurityVersion++;
        return row;
    }, adminOnly: true);

    public Task DeleteStudentAsync(int id) => WriteAsync("DeletedOrDeactivated", "Student", async (work, _) =>
    {
        var row = await Require<Student>(work, id);
        if (await work.Set<User>().Read().AnyAsync(x => x.StudentId == id) ||
            await work.Set<Grade>().Read().AnyAsync(x => x.StudentId == id) ||
            await work.Set<Attendance>().Read().AnyAsync(x => x.StudentId == id) ||
            await work.Set<Completion>().Read().AnyAsync(x => x.StudentId == id) ||
            await work.Set<BookLoan>().Read().AnyAsync(x => x.StudentId == id))
            row.Active = false;
        else
            work.Set<Student>().Remove(row);
        return row;
    }, adminOnly: true);

    public Task DeleteTeacherAsync(int id) => DeleteDirectoryEntry<Teacher>("Teacher", id, async work =>
        await work.Set<User>().Read().AnyAsync(x => x.TeacherId == id) ||
        await work.Set<SchoolClass>().Read().AnyAsync(x => x.SupervisorId == id) ||
        await work.Set<TeachingAssignment>().Read().AnyAsync(x => x.TeacherId == id));

    public Task DeleteClassAsync(int id) => DeleteDirectoryEntry<SchoolClass>("Class", id, async work =>
        await work.Set<Announcement>().Read().AnyAsync(x => x.ClassId == id) ||
        await work.Set<Student>().Read().AnyAsync(x => x.ClassId == id) ||
        await work.Set<TeachingAssignment>().Read().AnyAsync(x => x.ClassId == id));

    public Task DeleteSubjectAsync(int id) => DeleteDirectoryEntry<Subject>("Subject", id,
        work => work.Set<TeachingAssignment>().Read().AnyAsync(x => x.SubjectId == id));

    public Task DeleteAssignmentAsync(int id) => DeleteDirectoryEntry<TeachingAssignment>("Assignment", id,
        work => AssignmentHasHistory(work, id));

    private Task DeleteDirectoryEntry<T>(string entity, int id, Func<ISchoolWork, Task<bool>> hasHistory) where T : Record =>
        WriteAsync("Deleted", entity, async (work, _) =>
        {
            var row = await Require<T>(work, id);
            if (await hasHistory(work)) throw History();
            work.Set<T>().Remove(row);
            return row;
        }, adminOnly: true);

    private static async Task<bool> AssignmentHasHistory(ISchoolWork work, int id) =>
        await work.Set<Grade>().Read().AnyAsync(x => x.AssignmentId == id) ||
        await work.Set<Attendance>().Read().AnyAsync(x => x.AssignmentId == id) ||
        await work.Set<Coursework>().Read().AnyAsync(x => x.AssignmentId == id) ||
        await work.Set<Lesson>().Read().AnyAsync(x => x.AssignmentId == id);

    private static void SetPerson(Person row, Person input)
    {
        row.FirstName = Valid.Text(input.FirstName, 60, "Ad", "First name");
        row.LastName = Valid.Text(input.LastName, 60, "Soyad", "Last name");
        row.Phone = Valid.Phone(input.Phone);
        row.Active = input.Active;
    }

    private static SchoolException Inactive() =>
        new("Seçilmiş şəxs aktiv deyil.", "The selected person is inactive.");
}
