using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using EduManager.DataAccess;
using EduManager.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduManager.Business;

public sealed class SchoolException(string azerbaijani, string english) : Exception(azerbaijani)
{
    public string English { get; } = english;
}

public static class Passwords
{
    private const int Iterations = 600_000;
    private static readonly string Dummy = Hash("EduManager timing comparison only");

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2-sha256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string? storedHash)
    {
        var parts = (storedHash ?? Dummy).Split('$');
        if (password.Length > 150 || parts.Length != 4 || parts[0] != "pbkdf2-sha256" ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations) ||
            iterations is < 100_000 or > 2_000_000)
            return false;
        Span<byte> salt = stackalloc byte[16];
        Span<byte> expected = stackalloc byte[32];
        if (!Convert.TryFromBase64String(parts[2], salt, out var saltSize) || saltSize != salt.Length ||
            !Convert.TryFromBase64String(parts[3], expected, out var hashSize) || hashSize != expected.Length)
            return false;
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected) && storedHash != null;
    }

    public static void Validate(string password)
    {
        if (password.Length is < 12 or > 150 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw new SchoolException("Şifrədə 12–150 simvol, ən azı bir hərf və bir rəqəm olmalıdır.",
                "Use 12–150 characters, including at least one letter and one number.");
    }
}

public sealed record SessionInfo(int Id, string Username, Role Role, int? TeacherId, int? StudentId);
public sealed class SchoolSession
{
    public SessionInfo? Current { get; private set; }
    internal int SecurityVersion { get; private set; }
    internal int Failures { get; set; }
    internal DateTime BlockedUntil { get; set; }

    internal void Authorize(User user)
    {
        Current = new(user.Id, user.Username, user.Role, user.TeacherId, user.StudentId);
        SecurityVersion = user.SecurityVersion;
        Failures = 0;
        BlockedUntil = default;
    }

    public void Logout()
    {
        Current = null;
        SecurityVersion = 0;
    }
}

public sealed partial class SchoolService(ISchoolStore store, SchoolSession session, TimeProvider clock)
{
    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public async Task<SessionInfo> LoginAsync(string username, string password)
    {
        session.Logout();
        if (session.BlockedUntil > UtcNow)
            throw new SchoolException("Çoxlu uğursuz cəhd. 30 saniyə sonra yenidən yoxlayın.",
                "Too many failed attempts. Try again in 30 seconds.");

        var name = username.Trim().ToLowerInvariant();
        await using var work = store.Open();
        var user = await Accounts(work).SingleOrDefaultAsync(x => x.Username == name);
        var verified = await Task.Run(() => Passwords.Verify(password, user?.PasswordHash));
        if (user is null || !verified || !Enabled(user))
        {
            session.Failures++;
            if (session.Failures >= 5)
            {
                session.BlockedUntil = UtcNow.AddSeconds(30);
                session.Failures = 0;
            }
            throw new SchoolException("İstifadəçi adı və ya şifrə yanlışdır, yaxud hesab deaktivdir.",
                "The username or password is incorrect, or the account is disabled.");
        }
        AddAudit(work, user.Id, "SignIn", "Account", user.Id);
        await work.SaveAsync();
        session.Authorize(user);
        return session.Current!;
    }

    public async Task ChangePasswordAsync(string oldPassword, string newPassword)
    {
        Passwords.Validate(newPassword);
        if (oldPassword == newPassword)
            throw new SchoolException("Yeni şifrə əvvəlki şifrədən fərqli olmalıdır.", "Choose a different password.");
        User? changed = null;
        await WriteAsync("PasswordChanged", "Account", async (work, actor) =>
        {
            var account = await Require<User>(work, actor.Id);
            if (!await Task.Run(() => Passwords.Verify(oldPassword, account.PasswordHash)))
                throw new SchoolException("Cari şifrə yanlışdır.", "The current password is incorrect.");
            account.PasswordHash = await Task.Run(() => Passwords.Hash(newPassword));
            account.SecurityVersion++;
            changed = account;
            return account;
        });
        session.Authorize(changed!);
    }

    internal static IQueryable<User> Accounts(ISchoolWork work) =>
        work.Set<User>().Read().Include(x => x.Teacher).Include(x => x.Student);

    internal static bool Enabled(User user) =>
        user.Active && (user.Role == Role.Administrator || user.Teacher?.Active == true || user.Student?.Active == true);

    private async Task<User> Actor(ISchoolWork work)
    {
        var current = session.Current;
        if (current is null)
            throw Denied();

        var user = await Accounts(work).SingleOrDefaultAsync(x => x.Id == current.Id);
        if (user is null || !Enabled(user) || user.SecurityVersion != session.SecurityVersion || user.Role != current.Role)
        {
            session.Logout();
            throw new SchoolException("Sessiya bitib. Yenidən daxil olun.", "Your session ended. Sign in again.");
        }
        return user;
    }

    private static void Admin(User user)
    {
        if (user.Role != Role.Administrator)
            throw Denied();
    }

    private static SchoolException Denied() =>
        new("Bu əməliyyatı yerinə yetirmək üçün icazəniz yoxdur.", "You do not have permission for this operation.");

    private static SchoolException Missing() =>
        new("Qeyd tapılmadı və ya artıq mövcud deyil.", "The record could not be found.");

    private static SchoolException Duplicate() =>
        new("Eyni məlumatlarla qeyd artıq mövcuddur.", "A record with the same details already exists.");

    private static SchoolException History() =>
        new("Əlaqəli tarixçə olduğu üçün qeyd silinə bilməz.", "This record has related history and cannot be deleted.");

    private static async Task<T> Require<T>(ISchoolWork work, int id) where T : Record =>
        await work.Set<T>().FindAsync(id) ?? throw Missing();

    private static async Task<T> Edit<T>(ISchoolWork work, int id) where T : Record, new()
    {
        if (id != 0)
            return await Require<T>(work, id);
        var row = new T();
        work.Set<T>().Add(row);
        return row;
    }

    private async Task<T> ReadAsync<T>(Func<ISchoolWork, User, Task<T>> query)
    {
        await using var work = store.Open();
        return await query(work, await Actor(work));
    }

    private async Task WriteAsync(string action, string entity, Func<ISchoolWork, User, Task<Record?>> operation,
        bool adminOnly = false)
    {
        await using var work = store.Open();
        await using var transaction = await work.BeginWriteAsync();
        var actor = await Actor(work);
        if (adminOnly)
            Admin(actor);
        var target = await operation(work, actor);
        await work.SaveAsync();
        AddAudit(work, actor.Id, action, entity, target?.Id);
        await work.SaveAsync();
        await transaction.CommitAsync();
    }

    private void AddAudit(ISchoolWork work, int userId, string action, string entity, int? targetId) =>
        work.Set<AuditLog>().Add(new() { UserId = userId, UtcTime = UtcNow, Action = action, Entity = entity, TargetId = targetId });
}

internal static partial class Valid
{
    public static string Text(string? value, int max, string az, string en, bool optional = false)
    {
        var text = value?.Trim() ?? "";
        if (text.Length > max || (!optional && text.Length == 0))
            throw new SchoolException($"{az} üçün {(optional ? "ən çox" : "1–")}{max} simvol daxil edin.",
                $"{en} must contain {(optional ? "at most " : "1–")}{max} characters.");
        return text;
    }

    public static string Phone(string value, bool optional = true)
    {
        var phone = Text(value, 25, "Telefon", "Phone", optional);
        if (phone.Length > 0 && (!PhonePattern().IsMatch(phone) || phone.Count(char.IsAsciiDigit) is < 7 or > 15))
            throw new SchoolException("Telefon nömrəsi düzgün deyil.", "Enter a valid phone number.");
        return phone;
    }

    public static string Username(string value)
    {
        var name = value.Trim().ToLowerInvariant();
        if (!UsernamePattern().IsMatch(name))
            throw new SchoolException("İstifadəçi adı 3–64 latın hərfi, rəqəm, nöqtə və ya alt xətdən ibarət olmalıdır.",
                "Use 3–64 letters A–Z, digits, periods or underscores for the username.");
        return name;
    }

    public static void Enum<T>(T value) where T : struct, Enum
    {
        if (!System.Enum.IsDefined(value))
            throw new SchoolException("Siyahıdan düzgün seçim edin.", "Choose a valid option.");
    }

    [GeneratedRegex(@"\A\+?[0-9 ()-]+\z")]
    private static partial Regex PhonePattern();
    [GeneratedRegex(@"\A[a-z0-9][a-z0-9_.]{2,63}\z")]
    private static partial Regex UsernamePattern();
}

