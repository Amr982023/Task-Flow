using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Interfaces;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

/// <summary>The generic CRUD shared by every repository of an entity with an int Id.</summary>
public class GenericRepository<T> : IGenericRepository<T> where T : BaseEntity
{
    protected GenericRepository(AppDbContext context)
    {
        Context = context;
        Set = context.Set<T>();
    }

    protected AppDbContext Context { get; }
    protected DbSet<T> Set { get; }

    // FirstOrDefault (not Find) so global query filters such as the task soft-delete filter are applied.
    public virtual Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Set.ToListAsync(cancellationToken);

    public virtual async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => await Set.Where(predicate).ToListAsync(cancellationToken);

    public virtual Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(predicate, cancellationToken);

    public virtual Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Set.AnyAsync(predicate, cancellationToken);

    public virtual Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default)
        => predicate is null ? Set.CountAsync(cancellationToken) : Set.CountAsync(predicate, cancellationToken);

    public virtual async Task<PagedData<T>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<T, bool>>? predicate = null,
        Expression<Func<T, object>>? orderBy = null,
        bool descending = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<T> query = Set.AsNoTracking();
        if (predicate is not null) query = query.Where(predicate);

        var total = await query.CountAsync(cancellationToken);

        query = orderBy is null
            ? query.OrderBy(e => e.Id)
            : descending ? query.OrderByDescending(orderBy) : query.OrderBy(orderBy);

        var items = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new PagedData<T>(items, total);
    }

    public virtual async Task AddAsync(T entity, CancellationToken cancellationToken = default)
        => await Set.AddAsync(entity, cancellationToken);

    public virtual Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        => Set.AddRangeAsync(entities, cancellationToken);

    public virtual void Update(T entity)
    {
        // A tracked entity is already followed by the change tracker; only a detached one needs attaching.
        if (Context.Entry(entity).State == EntityState.Detached) Set.Update(entity);
    }

    public virtual void Remove(T entity) => Set.Remove(entity);

    public virtual void RemoveRange(IEnumerable<T> entities) => Set.RemoveRange(entities);
}
