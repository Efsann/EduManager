using System.Data;
using EduManager.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EduManager.DataAccess;

public interface IRepository<T> where T : Record
{
    IQueryable<T> Query();
    IQueryable<T> Read();
    ValueTask<T?> FindAsync(int id);
    void Add(T entity);
    void Remove(T entity);
}

public interface ISchoolWork : IAsyncDisposable
{
    IRepository<T> Set<T>() where T : Record;
    Task<int> SaveAsync();
    Task<IDbContextTransaction> BeginWriteAsync();
}

public interface ISchoolStore
{
    ISchoolWork Open();
}

public sealed class EfSchoolStore(DbContextOptions<SchoolDbContext> options) : ISchoolStore
{
    public ISchoolWork Open() => new SchoolWork(new SchoolDbContext(options));
}

internal sealed class SchoolWork(SchoolDbContext context) : ISchoolWork
{
    public IRepository<T> Set<T>() where T : Record => new EfRepository<T>(context.Set<T>());
    public Task<int> SaveAsync() => context.SaveChangesAsync();
    public ValueTask DisposeAsync() => context.DisposeAsync();

    public async Task<IDbContextTransaction> BeginWriteAsync()
    {
        var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            if (context.Database.IsSqlServer())
                await context.Database.ExecuteSqlRawAsync("""
                    DECLARE @lockResult int;
                    EXEC @lockResult = sp_getapplock
                        @Resource = N'EduManager.Write', @LockMode = 'Exclusive',
                        @LockOwner = 'Transaction', @LockTimeout = 10000;
                    IF @lockResult < 0 THROW 51000, 'EduManager write lock timeout.', 1;
                    """);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}

internal sealed class EfRepository<T>(DbSet<T> set) : IRepository<T> where T : Record
{
    public IQueryable<T> Query() => set;
    public IQueryable<T> Read() => set.AsNoTracking();
    public ValueTask<T?> FindAsync(int id) => set.FindAsync(id);
    public void Add(T entity) => set.Add(entity);
    public void Remove(T entity) => set.Remove(entity);
}

