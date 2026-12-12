using TaskFlow.Domain.Entities;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Domain.Interfaces.Repositories;

public interface INotificationRepository : IGenericRepository<Notification>
{
    /// <summary>Newest first.</summary>
    Task<PagedData<Notification>> GetPagedForUserAsync(
        int userId, bool unreadOnly, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    Task<int> CountUnreadAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>Tracked unread notifications, used by "mark all as read".</summary>
    Task<IReadOnlyList<Notification>> GetUnreadForUserAsync(int userId, CancellationToken cancellationToken = default);
}
