using TaskFlow.Domain.Entities;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface IOutboxMessageRepository : IGenericRepository<OutboxMessage>
{
    /// <summary>Oldest unprocessed messages that did not exceed the retry limit (tracked).</summary>
    Task<IReadOnlyList<OutboxMessage>> GetPendingBatchAsync(
        int batchSize, int maxRetryCount, CancellationToken cancellationToken = default);

    /// <summary>Bulk-deletes processed messages older than the cutoff. Returns the number of deleted rows.</summary>
    Task<int> DeleteProcessedOlderThanAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default);
}
