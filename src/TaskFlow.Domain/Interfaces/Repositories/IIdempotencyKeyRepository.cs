using TaskFlow.Domain.Entities;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface IIdempotencyKeyRepository
{
    Task<IdempotencyKey?> GetAsync(int userId, string key, CancellationToken cancellationToken = default);

    Task AddAsync(IdempotencyKey idempotencyKey, CancellationToken cancellationToken = default);

    void Remove(IdempotencyKey idempotencyKey);

    /// <summary>Bulk-deletes expired keys. Returns the number of deleted rows.</summary>
    Task<int> DeleteExpiredAsync(DateTime utcNow, CancellationToken cancellationToken = default);
}
