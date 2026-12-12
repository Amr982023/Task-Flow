using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Interfaces.Repositories;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class TaskAttachmentRepository : GenericRepository<TaskAttachment>, ITaskAttachmentRepository
{
    public TaskAttachmentRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<TaskAttachment>> GetByTaskAsync(int taskId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().Where(a => a.TaskId == taskId).OrderByDescending(a => a.UploadedAt).ToListAsync(cancellationToken);
}
