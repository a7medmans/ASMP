using ASMP.Domain.Common;

namespace ASMP.Application.Abstractions.Persistence;

public interface IReadRepository<T> where T : Entity
{
    Task<T?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<T?> GetByPublicIdAsync(Guid publicId, CancellationToken ct = default);
    IQueryable<T> QueryNoTracking();
}

public interface IRepository<T> : IReadRepository<T> where T : Entity
{
    IQueryable<T> Query();
    Task AddAsync(T entity, CancellationToken ct = default);
    void Update(T entity);
    void Remove(T entity);
}

public interface IUnitOfWork
{
    IRepository<T> Repository<T>() where T : Entity;
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default);
}
