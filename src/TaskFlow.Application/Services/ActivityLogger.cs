using System.Text.Json;
using System.Text.Json.Serialization;
using TaskFlow.Application.Common;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

public sealed class ActivityLogger : IActivityLogger
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _time;

    public ActivityLogger(IUnitOfWork uow, ICurrentUserService currentUser, TimeProvider time)
    {
        _uow = uow;
        _currentUser = currentUser;
        _time = time;
    }

    public async Task LogAsync(
        ActivityAction action,
        int? projectId,
        int? taskId,
        object? details = null,
        string? reason = null,
        int? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        var actor = actorUserId ?? _currentUser.UserId
            ?? throw new InvalidOperationException("An activity log entry needs an actor.");

        var detailsJson = details is null ? null : JsonSerializer.Serialize(details, JsonOptions);

        var log = ActivityLog.Create(actor, action, projectId, taskId, detailsJson, reason, _time.GetUtcNow().UtcDateTime);
        await _uow.ActivityLogs.AddAsync(log, cancellationToken);
    }
}
