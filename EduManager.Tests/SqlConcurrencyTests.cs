using EduManager.Business;
using EduManager.DataAccess;
using EduManager.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EduManager.Tests;

public sealed class SqlConcurrencyTests
{
    [SqlServerFact]
    public async Task TwoSessionsCannotBorrowTheSameLastCopy()
    {
        var server = Environment.GetEnvironmentVariable("EDUMANAGER_TEST_SQLSERVER")!;
        var sql = new SqlSchool(server, "EduManagerTest_" + Guid.NewGuid().ToString("N"), trustCertificate: true);
        try
        {
            await sql.MigrateAsync();
            var store = new EfSchoolStore(sql.Options);
            await new SchoolSetup(store, TimeProvider.System).InitializeAsync(demo: true);
            var first = new SchoolService(store, new SchoolSession(), TimeProvider.System);
            var second = new SchoolService(store, new SchoolSession(), TimeProvider.System);
            await first.LoginAsync("admin", "EduAdmin!2026");
            await second.LoginAsync("admin", "EduAdmin!2026");
            await first.SaveBookAsync(new Book { Title = "Paralel yoxlama", Author = "Tahir Məmmədli",
                Category = "Test", Isbn = "9780306406157", TotalCopies = 1 });
            var book = (await first.GetTableAsync(Module.Books, new("Paralel yoxlama"))).Rows.Single().Id;
            var students = (await first.GetLookupsAsync()).Students.Take(2).ToArray();
            var due = DateOnly.FromDateTime(DateTime.Today).AddDays(5);
            var successes = await Task.WhenAll(Borrow(first, students[0].Id), Borrow(second, students[1].Id));
            Assert.Single(successes, x => x);
            Assert.Equal(0, (await first.GetRecordAsync<Book>(book)).AvailableCopies);
            Assert.Single((await second.GetTableAsync(Module.Loans, new(BookId: book))).Rows);

            async Task<bool> Borrow(SchoolService service, int student)
            {
                try { await service.BorrowAsync(book, student, due); return true; }
                catch (SchoolException error) when (error.English == "No copies are available.") { return false; }
            }
        }
        finally
        {
            await using var context = new SchoolDbContext(sql.Options);
            await context.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    public async Task RefusesAnotherApplicationDatabaseWithoutCreatingEduManagerTables()
    {
        var server = Environment.GetEnvironmentVariable("EDUMANAGER_TEST_SQLSERVER")!;
        var name = "EduManagerTest_" + Guid.NewGuid().ToString("N");
        var sql = new SqlSchool(server, name, trustCertificate: true);
        var configuration = new SqlConnectionStringBuilder { DataSource = server, InitialCatalog = "master",
            IntegratedSecurity = true, TrustServerCertificate = true };
        await using var master = new SqlConnection(configuration.ConnectionString);
        await master.OpenAsync();
        await using var create = new SqlCommand($"CREATE DATABASE [{name}];", master);
        await create.ExecuteNonQueryAsync();
        try
        {
            configuration.InitialCatalog = name;
            await using var other = new SqlConnection(configuration.ConnectionString);
            await other.OpenAsync();
            await using var unrelated = new SqlCommand("CREATE TABLE dbo.Unrelated (Id int NOT NULL PRIMARY KEY);", other);
            await unrelated.ExecuteNonQueryAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(sql.MigrateAsync);
            await using var count = new SqlCommand("SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0;", other);
            Assert.Equal(1, await count.ExecuteScalarAsync());
        }
        finally
        {
            await using var context = new SchoolDbContext(sql.Options);
            await context.Database.EnsureDeletedAsync();
        }
    }
}

