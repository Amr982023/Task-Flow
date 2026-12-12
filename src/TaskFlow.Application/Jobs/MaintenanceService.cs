using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Settings;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Jobs;

public sealed class MaintenanceService : IMaintenanceService
{
    private readonly IUnitOfWork _uow;
    private readonly TimeProvider _time;
    private readonly BackgroundJobSettings _settings;
    private readonly ILogger<MaintenanceService> _logger;

    public MaintenanceService(
        IUnitOfWork uow,
        TimeProvider time,
        IOptions<BackgroundJobSettings> settings,
        ILogger<MaintenanceService> logger)
    {
        _uow = uow;
        _time = time;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task CleanupAsync(CancellationToken cancellationToken = default)
    {
        var now = _time.GetUtcNow().UtcDateTime;

        var expiredKeys = await _uow.IdempotencyKeys.DeleteExpiredAsync(now, cancellationToken);
        var oldMessages = await _uow.OutboxMessages.DeleteProcessedOlderThanAsync(
            now.AddDays(-_settings.OutboxRetentionDays), cancellationToken);

        _logger.LogInformation(
            "Maintenance finished: {ExpiredKeys} idempotency keys and {OldMessages} outbox messages removed",
            expiredKeys, oldMessages);
    }
}
