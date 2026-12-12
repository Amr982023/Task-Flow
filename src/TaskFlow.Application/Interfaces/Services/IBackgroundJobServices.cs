namespace TaskFlow.Application.Interfaces.Services;

public interface IOutboxProcessor
{
    /// <summary>Delivers pending outbox messages (emails). Returns how many were processed.</summary>
    Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default);
}

public interface IReminderService
{
    /// <summary>Creates due-soon and overdue notifications once per task. Returns how many tasks were handled.</summary>
    Task<int> SendRemindersAsync(CancellationToken cancellationToken = default);
}

public interface IMaintenanceService
{
    /// <summary>Removes expired idempotency keys and old processed outbox messages.</summary>
    Task CleanupAsync(CancellationToken cancellationToken = default);
}
