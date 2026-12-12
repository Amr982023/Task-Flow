using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Settings;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Jobs;

/// <summary>
/// Delivers the messages written to the outbox in the same transaction as the business change.
/// Delivery is at-least-once: if the process stops after sending and before saving, the email may be sent twice.
/// </summary>
public sealed class OutboxProcessor : IOutboxProcessor
{
    private readonly IUnitOfWork _uow;
    private readonly IEmailSender _emailSender;
    private readonly TimeProvider _time;
    private readonly BackgroundJobSettings _settings;
    private readonly ILogger<OutboxProcessor> _logger;

    public OutboxProcessor(
        IUnitOfWork uow,
        IEmailSender emailSender,
        TimeProvider time,
        IOptions<BackgroundJobSettings> settings,
        ILogger<OutboxProcessor> logger)
    {
        _uow = uow;
        _emailSender = emailSender;
        _time = time;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        var batch = await _uow.OutboxMessages.GetPendingBatchAsync(
            _settings.OutboxBatchSize, _settings.OutboxMaxRetries, cancellationToken);

        var processed = 0;

        foreach (var message in batch)
        {
            try
            {
                await HandleAsync(message, cancellationToken);
                message.MarkProcessed(_time.GetUtcNow().UtcDateTime);
                processed++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Outbox message {MessageId} ({Type}) failed", message.Id, message.Type);
                message.MarkFailed(ex.Message);
            }

            // Saved one by one, so a crash never forgets a message that was already delivered.
            await _uow.SaveChangesAsync(cancellationToken);
        }

        return processed;
    }

    private async Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        switch (message.Type)
        {
            case OutboxMessageTypes.EmailNotification:
                var payload = JsonSerializer.Deserialize<EmailNotificationPayload>(message.Payload)
                    ?? throw new InvalidOperationException("The email payload is empty.");

                var user = await _uow.Users.GetByIdAsync(payload.UserId, cancellationToken);
                if (user is null || !user.IsActive) return; // nobody to notify any more

                await _emailSender.SendAsync(user.Email, user.FullName, payload.Subject, payload.Body, cancellationToken);
                break;

            default:
                throw new InvalidOperationException($"Unknown outbox message type '{message.Type}'.");
        }
    }
}
