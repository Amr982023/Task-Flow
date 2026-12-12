using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Filters;
using TaskFlow.Domain.Interfaces.Repositories;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(AppDbContext context) : base(context)
    {
    }

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, int? excludeUserId = null, CancellationToken cancellationToken = default)
        => excludeUserId is { } excluded
            ? Set.AnyAsync(u => u.Email == email && u.Id != excluded, cancellationToken)
            : Set.AnyAsync(u => u.Email == email, cancellationToken);

    public async Task<IReadOnlyList<User>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.ToList();
        return await Set.AsNoTracking().Where(u => idList.Contains(u.Id)).ToListAsync(cancellationToken);
    }

    public async Task<PagedData<User>> SearchAsync(UserFilter filter, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        IQueryable<User> query = Set.AsNoTracking();

        if (filter.IsActive is { } isActive) query = query.Where(u => u.IsActive == isActive);
        if (filter.SystemRole is { } role) query = query.Where(u => u.SystemRole == role);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = QueryHelpers.ContainsPattern(filter.Search);
            query = query.Where(u => EF.Functions.ILike(u.FullName, pattern) || EF.Functions.ILike(u.Email, pattern));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(u => u.FullName).ThenBy(u => u.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedData<User>(items, total);
    }
}
