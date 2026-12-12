using TaskFlow.Domain.Entities;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface ITaskAttachmentRepository : IGenericRepository<TaskAttachment>
{
    Task<IReadOnlyList<TaskAttachment>> GetByTaskAsync(int taskId, CancellationToken cancellationToken = default);
}
