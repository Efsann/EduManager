using EduManager.DataAccess;
using EduManager.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduManager.Business;

public sealed record AttendanceMark(int StudentId, AttendanceStatus Status, string? Notes = null);

public sealed partial class SchoolService
{
    public Task SaveGradeAsync(Grade input) => WriteAsync(input.Id == 0 ? "Created" : "Updated", "Grade", async (work, actor) =>
    {
        var assignment = await ManageAssignment(work, actor, input.AssignmentId);
        var row = await Edit<Grade>(work, input.Id);
        if (row.Id != 0) await ManageAssignment(work, actor, row.AssignmentId);
        if (row.CourseworkId != null) throw LinkedResult();
        ValidateDate(input.Date);
        Valid.Enum(input.Type);
        if (input.Score is < 0 or > 100)
            throw new SchoolException("Qiymət 0–100 aralığında olmalıdır.", "The score must be between 0 and 100.");
        await CheckStudent(work, assignment, input.StudentId, input.Date,
            row.Id != 0 && row.StudentId == input.StudentId && row.AssignmentId == input.AssignmentId && row.Date == input.Date);
        if (await work.Set<Grade>().Read().AnyAsync(x => x.CourseworkId == null && x.Id != input.Id && x.StudentId == input.StudentId &&
            x.AssignmentId == input.AssignmentId && x.Date == input.Date && x.Type == input.Type))
            throw Duplicate();
        row.StudentId = input.StudentId;
        row.AssignmentId = input.AssignmentId;
        row.Date = input.Date;
        row.Type = input.Type;
        row.Score = input.Score;
        row.Title = Valid.Text(input.Title, 130, "Başlıq", "Title", true);
        row.Notes = Valid.Text(input.Notes, 500, "Qeydlər", "Notes", true);
        return row;
    });

    public Task DeleteGradeAsync(int id) => WriteAsync("Deleted", "Grade", async (work, actor) =>
    {
        var row = await Require<Grade>(work, id);
        await ManageAssignment(work, actor, row.AssignmentId);
        if (row.CourseworkId != null) throw LinkedResult();
        work.Set<Grade>().Remove(row);
        return row;
    });

    public Task SaveAttendanceAsync(int assignmentId, DateOnly date, IReadOnlyCollection<AttendanceMark> marks) =>
        WriteAsync("SessionSaved", "Attendance", async (work, actor) =>
        {
            var assignment = await ManageAssignment(work, actor, assignmentId);
            ValidateDate(date);
            if (marks.Count is < 1 or > 100 || marks.Select(x => x.StudentId).Distinct().Count() != marks.Count)
                throw new SchoolException("Siyahıda 1–100 fərqli şagird olmalıdır.", "Select 1–100 distinct students.");
            var ids = marks.Select(x => x.StudentId).ToArray();
            var existing = await work.Set<Attendance>().Query()
                .Where(x => x.AssignmentId == assignmentId && x.Date == date && ids.Contains(x.StudentId))
                .ToDictionaryAsync(x => x.StudentId);
            var students = await work.Set<Student>().Read().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
            foreach (var mark in marks)
            {
                Valid.Enum(mark.Status);
                if (!students.TryGetValue(mark.StudentId, out var student)) throw Missing();
                existing.TryGetValue(mark.StudentId, out var row);
                ValidateEnrollment(student, assignment, date, row != null);
                if (row is null)
                {
                    row = new() { AssignmentId = assignmentId, Date = date, StudentId = mark.StudentId };
                    work.Set<Attendance>().Add(row);
                }
                row.Status = mark.Status;
                if (mark.Notes != null) row.Notes = Valid.Text(mark.Notes, 500, "Qeyd", "Notes", true);
            }
            return assignment;
        });

    public Task SaveLessonAsync(Lesson input) => WriteAsync(input.Id == 0 ? "Created" : "Updated", "Lesson", async (work, _) =>
    {
        var assignment = await Require<TeachingAssignment>(work, input.AssignmentId);
        if (!(await Require<Teacher>(work, assignment.TeacherId)).Active) throw Inactive();
        var room = Valid.Text(input.Classroom, 40, "Kabinet", "Classroom").ToUpperInvariant();
        if (input.Day is < 1 or > 5 || input.StartMinute is < 0 or >= 1440 ||
            input.Duration is < 5 or > 240 || input.StartMinute + input.Duration > 1440)
            throw new SchoolException("Həftəiçi gün və gün daxilində 5–240 dəqiqəlik dərs seçin.",
                "Choose a weekday and a lesson of 5–240 minutes that ends on the same day.");
        if (await work.Set<Lesson>().Read().AnyAsync(x => x.Id != input.Id && x.Day == input.Day &&
            x.StartMinute < input.StartMinute + input.Duration && input.StartMinute < x.StartMinute + x.Duration &&
            (x.Classroom == room || x.Assignment.ClassId == assignment.ClassId || x.Assignment.TeacherId == assignment.TeacherId)))
            throw new SchoolException("Həmin vaxtda sinif, müəllim və ya kabinet məşğuldur.",
                "The class, teacher or classroom already has a lesson during that time.");
        if (await ExamOverlap(work, assignment, null, input.Day, input.StartMinute, input.Duration, room, 0)) throw Conflict();
        var row = await Edit<Lesson>(work, input.Id);
        row.AssignmentId = assignment.Id;
        row.Day = input.Day;
        row.Classroom = room;
        row.StartMinute = input.StartMinute;
        row.Duration = input.Duration;
        return row;
    }, adminOnly: true);

    public Task DeleteLessonAsync(int id) => DeleteDirectoryEntry<Lesson>("Lesson", id, _ => Task.FromResult(false));

    private static async Task<TeachingAssignment> ManageAssignment(ISchoolWork work, User actor, int id)
    {
        if (actor.Role is not (Role.Administrator or Role.Teacher)) throw Denied();
        var assignment = await Require<TeachingAssignment>(work, id);
        if (actor.Role == Role.Teacher && assignment.TeacherId != actor.TeacherId) throw Denied();
        return assignment;
    }

    private static async Task CheckStudent(ISchoolWork work, TeachingAssignment assignment, int id,
        DateOnly date, bool historical) =>
        ValidateEnrollment(await Require<Student>(work, id), assignment, date, historical);

    private static void ValidateEnrollment(Student student, TeachingAssignment assignment, DateOnly date, bool historical)
    {
        if (date < student.EnrolledOn || (!historical && (student.ClassId != assignment.ClassId || !student.Active)))
            throw new SchoolException("Bu qeyd üçün şagirdin sinfi, aktivliyi və qəbul tarixini yoxlayın.",
                "Check the student's enrollment date, class and active status for this record.");
    }

    private static SchoolException LinkedResult() => new("Əlaqəli balı imtahan və ya ev tapşırığı bölməsində dəyişin.",
        "Edit linked results in Examinations or Homework.");

    public Task SaveJournalAsync(int assignmentId, DateOnly date, AssessmentType type, string title, IReadOnlyList<ResultEntry> entries) =>
        WriteAsync("SessionSaved", "Grade", async (work, actor) =>
        {
            var assignment = await ManageAssignment(work, actor, assignmentId);
            ValidateDate(date);
            Valid.Enum(type);
            if (entries.Count == 0 || entries.DistinctBy(x => x.StudentId).Count() != entries.Count) throw InvalidResult();
            var rows = await work.Set<Grade>().Query().Where(x => x.AssignmentId == assignmentId && x.Date == date &&
                x.Type == type && x.CourseworkId == null).ToDictionaryAsync(x => x.StudentId);
            foreach (var entry in entries)
            {
                if (entry.Points is not (>= 0 and <= 100)) throw InvalidResult();
                await CheckStudent(work, assignment, entry.StudentId, date, rows.ContainsKey(entry.StudentId));
                if (!rows.TryGetValue(entry.StudentId, out var row))
                {
                    row = new Grade { AssignmentId = assignmentId, Date = date, Type = type, StudentId = entry.StudentId };
                    work.Set<Grade>().Add(row);
                }
                row.Score = entry.Points.Value;
                if (title.Length > 0) row.Title = Valid.Text(title, 130, "Başlıq", "Title");
                row.Notes = Valid.Text(entry.Notes, 500, "Qeyd", "Notes", true);
            }
            return assignment;
        });

    public Task<List<Grade>> JournalAsync(int assignment, DateOnly date, AssessmentType type) => ReadAsync(async (work, actor) =>
    {
        await ManageAssignment(work, actor, assignment);
        return await work.Set<Grade>().Read().Where(x => x.AssignmentId == assignment && x.Date == date &&
            x.Type == type && x.CourseworkId == null).ToListAsync();
    });

    private void ValidateDate(DateOnly value)
    {
        if (value < new DateOnly(2000, 1, 1) || value > Today)
            throw new SchoolException("Tarix 2000-ci ildən bu günədək olmalıdır.", "Choose a date between 2000 and today.");
    }
}

public sealed record GradeSummary(int Count, double? Average, int? Minimum, int? Maximum);
public sealed record AttendanceSummary(int Present, int Absent, int Late, int Excused)
{
    public int Total => Present + Absent + Late + Excused;
    public double? Rate => Total == 0 ? null : (Present + Late) * 100.0 / Total;

    public static AttendanceSummary From(IEnumerable<AttendanceStatus> statuses)
    {
        var counts = statuses.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        return new(counts.GetValueOrDefault(AttendanceStatus.Present), counts.GetValueOrDefault(AttendanceStatus.Absent),
            counts.GetValueOrDefault(AttendanceStatus.Late), counts.GetValueOrDefault(AttendanceStatus.Excused));
    }
}
