using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Settings;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Exceptions;
using TaskFlow.Domain.Interfaces;
using Microsoft.Extensions.Options;

namespace TaskFlow.Application.Services;

/// <summary>
/// Idempotency in three steps, easy to trace in the idempotency_keys table:
/// 1) Begin: insert the key (the unique key blocks a concurrent duplicate) -> Proceed.
/// 2) The operation runs.
/// 3) Complete: store the response, so a retry with the same key gets it back (Replay).
/// If the operation fails, the key is released so the client can retry.
/// </summary>
public sealed class IdempotencyService : IIdempotencyService
{
    private readonly IUnitOfWork _uow;
    private readonly TimeProvider _time;
    private readonly IdempotencySettings _settings;

    public IdempotencyService(IUnitOfWork uow, TimeProvider time, IOptions<IdempotencySettings> settings)
    {
        _uow = uow;
        _time = time;
        _settings = settings.Value;
    }

    public async Task<IdempotencyBeginResult> BeginAsync(
        int userId, string key, string requestHash, CancellationToken cancellationToken = default)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var existing = await _uow.IdempotencyKeys.GetAsync(userId, key, cancellationToken);

        if (existing is not null && existing.IsExpired(now))
        {
            _uow.IdempotencyKeys.Remove(existing);
            await _uow.SaveChangesAsync(cancellationToken);
            existing = null;
        }

        if (existing is not null)
        {
            if (!existing.MatchesRequest(requestHash))
                return new IdempotencyBeginResult(IdempotencyOutcome.RequestMismatch);

            return existing.IsCompleted
                ? new IdempotencyBeginResult(IdempotencyOutcome.Replay, existing.ResponseStatusCode, existing.ResponseBody)
                : new IdempotencyBeginResult(IdempotencyOutcome.InProgress);
        }

        var entry = IdempotencyKey.Start(userId, key, requestHash, now, TimeSpan.FromHours(_settings.KeyLifetimeHours));
        await _uow.IdempotencyKeys.AddAsync(entry, cancellationToken);

        try
        {
            await _uow.SaveChangesAsync(cancellationToken);
            return new IdempotencyBeginResult(IdempotencyOutcome.Proceed);
        }
        catch (DuplicateEntityException)
        {
            // Another request inserted the same key a moment ago.
            return new IdempotencyBeginResult(IdempotencyOutcome.InProgress);
        }
    }

    public async Task CompleteAsync(
        int userId, string key, int statusCode, string? responseBody, CancellationToken cancellationToken = default)
    {
        var entry = await _uow.IdempotencyKeys.GetAsync(userId, key, cancellationToken);
        if (entry is null) return;

        entry.Complete(statusCode, responseBody);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    public async Task ReleaseAsync(int userId, string key, CancellationToken cancellationToken = default)
    {
        var entry = await _uow.IdempotencyKeys.GetAsync(userId, key, cancellationToken);
        if (entry is null) return;

        _uow.IdempotencyKeys.Remove(entry);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
