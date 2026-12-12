using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface INotificationPreferenceRepository : IGenericRepository<NotificationPreference>
{
    Task<IReadOnlyList<NotificationPreference>> GetByUserAsync(int userId, CancellationToken cancellationToken = default);

    Task<NotificationPreference?> GetAsync(int userId, NotificationType type, CancellationToken cancellationToken = default);

    /// <summary>Preferences of many users for one notification type (notification fan-out).</summary>
    Task<IReadOnlyList<NotificationPreference>> GetByUsersAndTypeAsync(
        IReadOnlyCollection<int> userIds, NotificationType type, CancellationToken cancellationToken = default);
}
