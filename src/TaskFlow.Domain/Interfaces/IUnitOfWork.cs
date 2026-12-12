using TaskFlow.Domain.Common;
using TaskFlow.Domain.Interfaces.Repositories;

namespace TaskFlow.Domain.Interfaces;

/// <summary>
/// The single entry point of the application layer to persistence.
/// Services use the repositories exposed here and never touch DbContext directly.
/// </summary>
public interface IUnitOfWork
{
    IUserRepository Users { get; }
    IProjectRepository Projects { get; }
    IProjectMemberRepository ProjectMembers { get; }
    IProjectTaskRepository Tasks { get; }
    ITaskAssigneeRepository TaskAssignees { get; }
    ITaskDependencyRepository TaskDependencies { get; }
    ITaskAssignmentRejectionRepository AssignmentRejections { get; }
    ITaskReviewRepository TaskReviews { get; }
    ITaskStatusHistoryRepository TaskStatusHistory { get; }
    ITaskCommentRepository TaskComments { get; }
    ITaskAttachmentRepository TaskAttachments { get; }
    INotificationRepository Notifications { get; }
    INotificationPreferenceRepository NotificationPreferences { get; }
    IActivityLogRepository ActivityLogs { get; }
    IProjectExtensionRequestRepository ExtensionRequests { get; }
    IOutboxMessageRepository OutboxMessages { get; }
    IIdempotencyKeyRepository IdempotencyKeys { get; }

    /// <summary>
    /// Saves every pending change in one database transaction.
    /// Throws <see cref="Exceptions.ConcurrencyException"/> or <see cref="Exceptions.DuplicateEntityException"/>.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Runs several steps (possibly several SaveChanges calls) in one transaction.</summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken = default);

    Task ExecuteInTransactionAsync(Func<Task> operation, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tells the persistence layer which RowVersion the client originally read,
    /// so the update fails if the row changed in the meantime (optimistic concurrency).
    /// </summary>
    void SetExpectedRowVersion<TEntity>(TEntity entity, uint rowVersion) where TEntity : class, IVersioned;
}
