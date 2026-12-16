using System.Text.RegularExpressions;
using EduManager.Business;
using EduManager.DataAccess;
using EduManager.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EduManager.Tests;

internal sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EDUMANAGER_TEST_SQLSERVER")))
            Skip = "Set EDUMANAGER_TEST_SQLSERVER to run isolated SQL Server integration tests.";
    }
}

public sealed class SqlServerTests
{
    private static string Server => Environment.GetEnvironmentVariable("EDUMANAGER_TEST_SQLSERVER")!;

    [SqlServerFact]
    public async Task MigratesSeedsReopensAndQueriesAllPagesOnSqlServer()
    {
        var name = "EduManagerTest_" + Guid.NewGuid().ToString("N");
        var sql = new SqlSchool(Server, name, trustCertificate: true);
        try
        {
            await sql.MigrateAsync();
            var store = new EfSchoolStore(sql.Options);
            await new SchoolSetup(store, TimeProvider.System).InitializeAsync(demo: true);
            await sql.MigrateAsync();
            await new SchoolSetup(store, TimeProvider.System).InitializeAsync(demo: true);

            var service = new SchoolService(new EfSchoolStore(sql.Options), new SchoolSession(), TimeProvider.System);
            await service.LoginAsync("admin", "EduAdmin!2026");
            Assert.Equal(120, (await service.GetDashboardAsync()).Students);
            Assert.NotEmpty((await service.GetLookupsAsync()).Assignments);
            Assert.Equal(10, (await service.InsightsAsync()).ExamCount);
            await service.SaveEventAsync(new SchoolEvent { Title = "Persist", Start = DateOnly.FromDateTime(DateTime.Today), End = DateOnly.FromDateTime(DateTime.Today), Audience = Audience.Everyone });
            await service.MarkReadAsync();
            var reopened = new SchoolService(new EfSchoolStore(sql.Options), new SchoolSession(), TimeProvider.System);
            await reopened.LoginAsync("admin", "EduAdmin!2026");
            Assert.All(await reopened.NotificationsAsync(), x => Assert.True(x.Read));
            Assert.Single((await reopened.GetTableAsync(Module.Events, new("Persist"))).Rows);
            foreach (var module in Enum.GetValues<Module>())
            {
                var table = await service.GetTableAsync(module);
                Assert.NotEmpty(table.Headers);
                Assert.NotEmpty(table.Rows);
            }
            await service.LoginAsync("muellim", "EduTeacher!2026");
            Assert.NotEmpty((await service.GetTableAsync(Module.Grades)).Rows);
            Assert.NotEmpty((await service.InsightsAsync()).ByClass);
            await service.LoginAsync("sagird", "EduStudent!2026");
            Assert.NotEmpty((await service.GetDashboardAsync()).Announcements);
            Assert.Equal(9, (await service.GetTableAsync(Module.Grades)).Rows.Count);
            Assert.Empty((await service.InsightsAsync()).ByClass);
            await Assert.ThrowsAsync<SchoolException>(() => service.GetTableAsync(Module.Accounts));
        }
        finally { await RemoveTestDatabase(sql); }
    }

    [SqlServerFact]
    public async Task StandaloneSqlIsRepeatableAndBackupRestoresIntoNewDatabase()
    {
        var name = "EduManagerTest_" + Guid.NewGuid().ToString("N");
        var copy = new SqlSchool(Server, name + "_Copy", trustCertificate: true);
        var sql = new SqlSchool(Server, name, trustCertificate: true);
        var backup = Path.Combine(Path.GetTempPath(), name + ".bak");
        try
        {
            var script = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "SchoolDB.sql"))
                .Replace("[SchoolDB]", $"[{name}]").Replace("N'SchoolDB'", $"N'{name}'");
            // Reproduce sqlcmd sessions that start with QUOTED_IDENTIFIER OFF.
            await ExecuteScriptAsync("SET QUOTED_IDENTIFIER OFF;\nGO\n" + script);
            await ExecuteScriptAsync(script);
            await sql.MigrateAsync();
            var store = new EfSchoolStore(sql.Options);
            await new SchoolSetup(store, TimeProvider.System).InitializeAsync(demo: false, administratorPassword: "TestInstall!2026");
            await sql.BackupAsync(backup);
            await sql.RestoreCopyAsync(backup, copy.Database);
            var restored = new SchoolService(new EfSchoolStore(copy.Options), new SchoolSession(), TimeProvider.System);
            Assert.Equal(Role.Administrator, (await restored.LoginAsync("admin", "TestInstall!2026")).Role);
            Assert.Equal(0, (await restored.GetDashboardAsync()).Students);
            await Assert.ThrowsAsync<InvalidOperationException>(() => sql.RestoreCopyAsync(backup, copy.Database));
        }
        finally
        {
            await RemoveTestDatabase(copy);
            await RemoveTestDatabase(sql);
            if (File.Exists(backup)) File.Delete(backup);
        }
    }

    [SqlServerFact]
    public async Task UpgradePreservesExistingVersionOneEnrollment()
    {
        var sql = new SqlSchool(Server, "EduManagerTest_" + Guid.NewGuid().ToString("N"), trustCertificate: true);
        try
        {
            await using (var original = new SchoolDbContext(sql.Options))
            {
                await original.GetService<IMigrator>().MigrateAsync("20261204113039_InitialSchool");
                await original.Database.ExecuteSqlRawAsync("""
                    INSERT INTO Classes(Name, AcademicYear, Capacity) VALUES (N'6Q',2026,20);
                    INSERT INTO Students (FirstName,LastName,ClassId,Phone,Active,BirthDate,Gender,Guardian,GuardianPhone,Address,EnrolledOn)
                    VALUES (N'Əli',N'Nümunə',SCOPE_IDENTITY(),N'',1,'20140801',0,N'Valideyn',N'0500000000',N'Bakı','20260915');
                    """);
            }
            await sql.MigrateAsync();
            var store = new EfSchoolStore(sql.Options);
            await Assert.ThrowsAsync<SchoolException>(() => new SchoolSetup(store, TimeProvider.System).InitializeAsync(true));
            await new SchoolSetup(store, TimeProvider.System).InitializeAsync(false, "VersionOne!2026");
            var service = new SchoolService(store, new SchoolSession(), TimeProvider.System);
            await service.LoginAsync("admin", "VersionOne!2026");
            var student = Assert.Single((await service.GetTableAsync(Module.Students)).Rows);
            Assert.Equal("Əli", student.Values[0]);
            Assert.Equal("6Q", student.Values[2]);
            Assert.Equal("V1-" + student.Id, student.Values[10]);
            Assert.Empty((await service.GetTableAsync(Module.Homework)).Rows);
        }
        finally { await RemoveTestDatabase(sql); }
    }

    [SqlServerFact]
    public async Task UnavailableSqlServerDoesNotFallback()
    {
        var offline = new SqlSchool("tcp:127.0.0.1,1", "EduManagerTest_" + Guid.NewGuid().ToString("N"));
        await Assert.ThrowsAsync<SqlException>(() => offline.MigrateAsync());
        Assert.Equal("tcp:127.0.0.1,1", offline.Server);
    }

    private static async Task ExecuteScriptAsync(string script)
    {
        var connectionString = new SqlConnectionStringBuilder { InitialCatalog = "master", DataSource = Server,
            IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        foreach (var batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(batch)) continue;
            await using var command = new SqlCommand(batch, connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    private static async Task RemoveTestDatabase(SqlSchool sql)
    {
        if (!sql.Database.StartsWith("EduManagerTest_", StringComparison.Ordinal)) throw new InvalidOperationException();
        await using var context = new SchoolDbContext(sql.Options);
        await context.Database.EnsureDeletedAsync();
    }
}
