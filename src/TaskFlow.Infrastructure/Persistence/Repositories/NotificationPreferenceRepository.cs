using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Interfaces.Repositories;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class NotificationPreferenceRepository : GenericRepository<NotificationPreference>, INotificationPreferenceRepository
{
    public NotificationPreferenceRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<NotificationPreference>> GetByUserAsync(int userId, CancellationToken cancellationToken = default)
        => await Set.Where(p => p.UserId == userId).ToListAsync(cancellationToken);

    public Task<NotificationPreference?> GetAsync(int userId, NotificationType type, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(p => p.UserId == userId && p.NotificationType == type, cancellationToken);

    public async Task<IReadOnlyList<NotificationPreference>> GetByUsersAndTypeAsync(
        IReadOnlyCollection<int> userIds, NotificationType type, CancellationToken cancellationToken = default)
    {
        var ids = userIds.ToList();
        return await Set.AsNoTracking().Where(p => ids.Contains(p.UserId) && p.NotificationType == type).ToListAsync(cancellationToken);
    }
}
