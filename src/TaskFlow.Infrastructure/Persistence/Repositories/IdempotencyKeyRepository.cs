using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Interfaces.Repositories;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class IdempotencyKeyRepository : IIdempotencyKeyRepository
{
    private readonly AppDbContext _context;

    public IdempotencyKeyRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<IdempotencyKey?> GetAsync(int userId, string key, CancellationToken cancellationToken = default)
        => _context.IdempotencyKeys.FirstOrDefaultAsync(k => k.UserId == userId && k.Key == key, cancellationToken);

    public async Task AddAsync(IdempotencyKey idempotencyKey, CancellationToken cancellationToken = default)
        => await _context.IdempotencyKeys.AddAsync(idempotencyKey, cancellationToken);

    public void Remove(IdempotencyKey idempotencyKey) => _context.IdempotencyKeys.Remove(idempotencyKey);

    public Task<int> DeleteExpiredAsync(DateTime utcNow, CancellationToken cancellationToken = default)
        => _context.IdempotencyKeys.Where(k => k.ExpiresAt <= utcNow).ExecuteDeleteAsync(cancellationToken);
}
