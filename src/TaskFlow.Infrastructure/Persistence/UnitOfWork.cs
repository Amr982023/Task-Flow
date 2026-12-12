using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Exceptions;
using TaskFlow.Domain.Interfaces;
using TaskFlow.Domain.Interfaces.Repositories;
using TaskFlow.Infrastructure.Persistence.Repositories;

namespace TaskFlow.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    private IUserRepository? _users;
    private IProjectRepository? _projects;
    private IProjectMemberRepository? _projectMembers;
    private IProjectTaskRepository? _tasks;
    private ITaskAssigneeRepository? _taskAssignees;
    private ITaskDependencyRepository? _taskDependencies;
    private ITaskAssignmentRejectionRepository? _assignmentRejections;
    private ITaskReviewRepository? _taskReviews;
    private ITaskStatusHistoryRepository? _taskStatusHistory;
    private ITaskCommentRepository? _taskComments;
    private ITaskAttachmentRepository? _taskAttachments;
    private INotificationRepository? _notifications;
    private INotificationPreferenceRepository? _notificationPreferences;
    private IActivityLogRepository? _activityLogs;
    private IProjectExtensionRequestRepository? _extensionRequests;
    private IOutboxMessageRepository? _outboxMessages;
    private IIdempotencyKeyRepository? _idempotencyKeys;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public IUserRepository Users => _users ??= new UserRepository(_context);
    public IProjectRepository Projects => _projects ??= new ProjectRepository(_context);
    public IProjectMemberRepository ProjectMembers => _projectMembers ??= new ProjectMemberRepository(_context);
    public IProjectTaskRepository Tasks => _tasks ??= new ProjectTaskRepository(_context);
    public ITaskAssigneeRepository TaskAssignees => _taskAssignees ??= new TaskAssigneeRepository(_context);
    public ITaskDependencyRepository TaskDependencies => _taskDependencies ??= new TaskDependencyRepository(_context);
    public ITaskAssignmentRejectionRepository AssignmentRejections => _assignmentRejections ??= new TaskAssignmentRejectionRepository(_context);
    public ITaskReviewRepository TaskReviews => _taskReviews ??= new TaskReviewRepository(_context);
    public ITaskStatusHistoryRepository TaskStatusHistory => _taskStatusHistory ??= new TaskStatusHistoryRepository(_context);
    public ITaskCommentRepository TaskComments => _taskComments ??= new TaskCommentRepository(_context);
    public ITaskAttachmentRepository TaskAttachments => _taskAttachments ??= new TaskAttachmentRepository(_context);
    public INotificationRepository Notifications => _notifications ??= new NotificationRepository(_context);
    public INotificationPreferenceRepository NotificationPreferences => _notificationPreferences ??= new NotificationPreferenceRepository(_context);
    public IActivityLogRepository ActivityLogs => _activityLogs ??= new ActivityLogRepository(_context);
    public IProjectExtensionRequestRepository ExtensionRequests => _extensionRequests ??= new ProjectExtensionRequestRepository(_context);
    public IOutboxMessageRepository OutboxMessages => _outboxMessages ??= new OutboxMessageRepository(_context);
    public IIdempotencyKeyRepository IdempotencyKeys => _idempotencyKeys ??= new IdempotencyKeyRepository(_context);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // The UPDATE ... WHERE xmin = @original matched no row: somebody else changed it first.
            throw new ConcurrencyException(innerException: ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new DuplicateEntityException(innerException: ex);
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken = default)
    {
        // Already inside a transaction (nested call): just run, the outer one decides.
        if (_context.Database.CurrentTransaction is not null) return await operation();

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var result = await operation(); // an exception here rolls back when the transaction is disposed

        // A business failure returned as a Result must not leave half of the work committed.
        if (result is Result { IsFailure: true })
        {
            await transaction.RollbackAsync(cancellationToken);
            return result;
        }

        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task ExecuteInTransactionAsync(Func<Task> operation, CancellationToken cancellationToken = default)
        => await ExecuteInTransactionAsync(async () =>
        {
            await operation();
            return true;
        }, cancellationToken);

    public void SetExpectedRowVersion<TEntity>(TEntity entity, uint rowVersion) where TEntity : class, IVersioned
        => _context.Entry(entity).Property(nameof(IVersioned.RowVersion)).OriginalValue = rowVersion;
}
