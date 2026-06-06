using ASMP.Application.Abstractions.Persistence;
using ASMP.Domain.Common;
using ASMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ASMP.Infrastructure.Persistence.Repositories;

internal sealed class Repository<T>(AsmpDbContext db) : IRepository<T> where T : Entity
{
    private readonly DbSet<T> _set = db.Set<T>();

    public Task<T?> GetByIdAsync(long id, CancellationToken ct = default)
        => _set.FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<T?> GetByPublicIdAsync(Guid publicId, CancellationToken ct = default)
        => _set.FirstOrDefaultAsync(e => e.PublicId == publicId, ct);

    public IQueryable<T> Query() => _set.AsQueryable();
    public IQueryable<T> QueryNoTracking() => _set.AsNoTracking();

    public Task AddAsync(T entity, CancellationToken ct = default)
        => _set.AddAsync(entity, ct).AsTask();

    public void Update(T entity) => _set.Update(entity);
    public void Remove(T entity) => _set.Remove(entity);
}

internal sealed class UnitOfWork(AsmpDbContext db) : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = new();

    public IRepository<T> Repository<T>() where T : Entity
    {
        var type = typeof(T);
        if (!_repositories.TryGetValue(type, out var repo))
        {
            repo = new Repository<T>(db);
            _repositories[type] = repo;
        }
        return (IRepository<T>)repo;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => db.SaveChangesAsync(ct);

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            try
            {
                var result = await action(ct);
                if (result is Result domainResult && domainResult.IsFailure)
                {
                    await tx.RollbackAsync(ct);
                    return result;
                }

                await tx.CommitAsync(ct);
                return result;
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        });
    }
}
