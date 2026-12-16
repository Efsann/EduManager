using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace EduManager.DataAccess;

public sealed partial class SqlSchool(string server, string database = "SchoolDB", bool trustCertificate = false)
{
    public const string LocalDb = @"(localdb)\MSSQLLocalDB";
    public const string DefaultConnection = "Server=" + LocalDb + ";Database=SchoolDB;Integrated Security=True;";
    public string Server { get; } = server.Trim();
    public string Database { get; } = ValidateName(database);

    public DbContextOptions<SchoolDbContext> Options => new DbContextOptionsBuilder<SchoolDbContext>()
        .UseSqlServer(Connection(Database), sql => sql.CommandTimeout(60)).Options;

    private string Connection(string catalog) => new SqlConnectionStringBuilder
    {
        DataSource = Server,
        InitialCatalog = catalog,
        IntegratedSecurity = true,
        Encrypt = !Server.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase),
        TrustServerCertificate = trustCertificate,
        ConnectTimeout = 4,
        ApplicationName = "EduManager",
        PersistSecurityInfo = false,
        Pooling = catalog != "master"
    }.ConnectionString;

    public static IReadOnlyList<string> Candidates()
    {
        var candidates = new List<string> { LocalDb, @".\SQLEXPRESS", "." };
        if (OperatingSystem.IsWindows())
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL");
            if (key != null)
                candidates.AddRange(key.GetValueNames().Where(x => x != "MSSQLSERVER").Select(x => @".\" + x));
        }
        return candidates.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public static async Task<string?> DetectAsync()
    {
        foreach (var candidate in Candidates())
        {
            try
            {
                await using var connection = new SqlConnection(new SqlSchool(candidate, trustCertificate: true).Connection("master"));
                await connection.OpenAsync();
                return candidate;
            }
            catch (SqlException)
            {
                // Continue looking for an accessible local instance.
            }
        }
        return null;
    }

    public async Task MigrateAsync()
    {
        await using var master = new SqlConnection(Connection("master"));
        await master.OpenAsync();
        await LockCatalogAsync(master, Database);
        await using var command = new SqlCommand("SELECT DB_ID(@name);", master);
        command.Parameters.AddWithValue("@name", Database);
        var exists = await command.ExecuteScalarAsync() is not (null or DBNull);
        if (exists)
        {
            await using var connection = new SqlConnection(Connection(Database));
            await connection.OpenAsync();
            await using var inspection = new SqlCommand("""
                IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
                    SELECT CASE WHEN EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0) THEN 0 ELSE 1 END;
                ELSE
                    EXEC (N'SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory
                        WHERE MigrationId LIKE N''%[_]InitialSchool'') OR
                        NOT EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0 AND name <> N''__EFMigrationsHistory'')
                        THEN 1 ELSE 0 END;');
                """, connection);
            if (await inspection.ExecuteScalarAsync() is not 1)
                throw new InvalidOperationException("Bu verilənlər bazasında EduManager-ə aid olmayan cədvəllər var.");
        }

        await using var context = new SchoolDbContext(Options);
        await context.Database.MigrateAsync();
    }

    public async Task BackupAsync(string path)
    {
        await using var connection = new SqlConnection(Connection("master"));
        await connection.OpenAsync();
        await using var command = new SqlCommand($"""
            IF EXISTS (SELECT 1 FROM sys.dm_os_file_exists(@path) WHERE file_exists = 1)
                THROW 51002, 'Backup file already exists.', 1;
            BACKUP DATABASE [{Database}] TO DISK = @path WITH COPY_ONLY, CHECKSUM;
            """, connection)
        {
            CommandTimeout = 300
        };
        command.Parameters.AddWithValue("@path", path);
        await command.ExecuteNonQueryAsync();
    }

    public async Task RestoreCopyAsync(string path, string restoredDatabase)
    {
        var name = ValidateName(restoredDatabase);
        await using var connection = new SqlConnection(Connection("master"));
        await connection.OpenAsync();
        await LockCatalogAsync(connection, name);
        await using var exists = new SqlCommand("SELECT DB_ID(@name);", connection);
        exists.Parameters.AddWithValue("@name", name);
        if (await exists.ExecuteScalarAsync() is not (null or DBNull))
            throw new InvalidOperationException("Bərpa üçün boş, yeni verilənlər bazası adı seçin.");

        await using var files = new SqlCommand("RESTORE FILELISTONLY FROM DISK = @path WITH FILE = 1;", connection);
        files.Parameters.AddWithValue("@path", path);
        var logicalFiles = new List<(string Name, string Type)>();
        await using (var reader = await files.ExecuteReaderAsync())
            while (await reader.ReadAsync())
                logicalFiles.Add((reader.GetString(0), reader.GetString(2)));
        if (logicalFiles.Count(x => x.Type == "D") != 1 || logicalFiles.Count(x => x.Type == "L") != 1 || logicalFiles.Count != 2)
            throw new InvalidOperationException("Yalnız bir məlumat və bir jurnal faylı olan SchoolDB nüsxəsi dəstəklənir.");

        await using var paths = new SqlCommand("""
            SELECT CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultDataPath')),
                   CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultLogPath'));
            """, connection);
        string dataDirectory;
        string logDirectory;
        await using (var reader = await paths.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync() || reader.IsDBNull(0) || reader.IsDBNull(1))
                throw new InvalidOperationException("Serverin bərpa qovluqları müəyyən edilmədi.");
            dataDirectory = reader.GetString(0);
            logDirectory = reader.GetString(1);
        }

        var suffix = Guid.NewGuid().ToString("N");
        await using var restore = new SqlCommand($"""
            IF DB_ID(@target) IS NOT NULL OR EXISTS (SELECT 1 FROM sys.databases WHERE name = @target)
                THROW 51003, 'Restore destination already exists.', 1;
            RESTORE VERIFYONLY FROM DISK = @path WITH FILE = 1, CHECKSUM;
            RESTORE DATABASE [{name}] FROM DISK = @path WITH FILE = 1, CHECKSUM,
                MOVE @dataName TO @dataPath, MOVE @logName TO @logPath, RECOVERY;
            """, connection) { CommandTimeout = 300 };
        restore.Parameters.AddWithValue("@target", name);
        restore.Parameters.AddWithValue("@path", path);
        restore.Parameters.AddWithValue("@dataName", logicalFiles.Single(x => x.Type == "D").Name);
        restore.Parameters.AddWithValue("@logName", logicalFiles.Single(x => x.Type == "L").Name);
        restore.Parameters.AddWithValue("@dataPath", Path.Combine(dataDirectory, $"{name}_{suffix}.mdf"));
        restore.Parameters.AddWithValue("@logPath", Path.Combine(logDirectory, $"{name}_{suffix}.ldf"));
        await restore.ExecuteNonQueryAsync();
    }

    private static async Task LockCatalogAsync(SqlConnection connection, string database)
    {
        await using var command = new SqlCommand("""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = @resource, @LockMode = 'Exclusive',
                @LockOwner = 'Session', @LockTimeout = 15000;
            IF @result < 0 THROW 51000, 'Could not obtain the EduManager catalog lock.', 1;
            """, connection);
        command.Parameters.AddWithValue("@resource", "EduManager.Catalog." + database.ToUpperInvariant());
        await command.ExecuteNonQueryAsync();
    }

    private static string ValidateName(string name) => DatabaseName().IsMatch(name) ? name :
        throw new ArgumentException("Baza adı 1–64 latın hərfi, rəqəm və ya alt xətdən ibarət olmalıdır.");

    [GeneratedRegex(@"\A[A-Za-z][A-Za-z_0-9]{0,63}\z")]
    private static partial Regex DatabaseName();
}

