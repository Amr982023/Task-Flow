using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Interfaces.Repositories;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class OutboxMessageRepository : GenericRepository<OutboxMessage>, IOutboxMessageRepository
{
    public OutboxMessageRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingBatchAsync(
        int batchSize, int maxRetryCount, CancellationToken cancellationToken = default)
        => await Set
            .Where(m => m.ProcessedAt == null && m.RetryCount < maxRetryCount)
            .OrderBy(m => m.OccurredAt).ThenBy(m => m.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

    public Task<int> DeleteProcessedOlderThanAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default)
        => Set.Where(m => m.ProcessedAt != null && m.ProcessedAt < cutoffUtc).ExecuteDeleteAsync(cancellationToken);
}
