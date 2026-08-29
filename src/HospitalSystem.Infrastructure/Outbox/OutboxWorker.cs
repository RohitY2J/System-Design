using System.Text.Json;
using HospitalSystem.Contracts.Messages;
using HospitalSystem.Domain.Interfaces;
using HospitalSystem.Domain.Outbox;
using HospitalSystem.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace HospitalSystem.Infrastructure.Outbox;

/// <summary>
/// Background worker that polls OutboxMessages and publishes them to RabbitMQ via MassTransit.
/// 
/// Key design decisions:
/// - Creates a new DI scope per run (BackgroundService is Singleton, DbContext is Scoped)
/// - Locks messages before processing to prevent race conditions in multi-instance deployments
/// - Saves ProcessedAt per message (not per batch) — prevents full batch re-processing on crash
/// - Retries up to OutboxMessage.MaxRetries times before giving up (messages go to RabbitMQ DLQ)
/// </summary>
public class OutboxWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OutboxWorker> _logger;

    private const int BatchSize = 20;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(1);

    public OutboxWorker(IServiceProvider serviceProvider, ILogger<OutboxWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxWorker started. Polling every {Interval}s", PollInterval.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Unexpected error in OutboxWorker. Will retry after delay.");
            }

            await Task.Delay(PollInterval, stoppingToken);
        }

        _logger.LogInformation("OutboxWorker stopping.");
    }

    private async Task ProcessBatchAsync(CancellationToken ct)
    {
        // New scope per run — BackgroundService is Singleton, DbContext must be Scoped
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var publishEndpoint = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

        // Step 1: Fetch eligible messages
        var messages = await db.OutboxMessages
            .Where(m => m.ProcessedAt == null
                     && m.RetryCount < OutboxMessage.MaxRetries
                     && (m.LockedUntil == null || m.LockedUntil < DateTime.UtcNow))
            .OrderBy(m => m.OccurredAt)
            .Take(BatchSize)
            .ToListAsync(ct);

        if (!messages.Any())
            return;

        _logger.LogInformation("OutboxWorker processing {Count} messages", messages.Count);

        // Step 2: Lock all messages atomically before processing
        // Prevents other worker instances from picking up the same messages
        foreach (var msg in messages)
            msg.Lock(DateTime.UtcNow.Add(LockDuration));

        await db.SaveChangesAsync(ct);

        // Step 3: Process each message individually
        foreach (var message in messages)
        {
            await ProcessMessageAsync(message, publishEndpoint, db, ct);
        }
    }

    private async Task ProcessMessageAsync(
        OutboxMessage message,
        IPublishEndpoint publishEndpoint,
        AppDbContext db,
        CancellationToken ct)
    {
        try
        {
            // Deserialise and publish based on message type
            await PublishMessageAsync(message, publishEndpoint, ct);

            message.MarkProcessed();

            _logger.LogInformation(
                "Outbox message {Id} ({Type}) delivered successfully",
                message.Id, message.MessageType);
        }
        catch (Exception ex)
        {
            message.MarkFailed(ex.Message);

            _logger.LogError(ex,
                "Failed to deliver outbox message {Id} ({Type}). Attempt {Retry}/{Max}",
                message.Id, message.MessageType, message.RetryCount, OutboxMessage.MaxRetries);
        }

        // Save per message — not per batch
        // If worker crashes mid-batch, only processed messages are marked
        // Unprocessed ones will be retried after lock expires (1 minute)
        await db.SaveChangesAsync(ct);
    }

    private static async Task PublishMessageAsync(
        OutboxMessage outboxMessage,
        IPublishEndpoint publishEndpoint,
        CancellationToken ct)
    {
        // Route to the correct message type and publish to RabbitMQ
        switch (outboxMessage.MessageType)
        {
            case nameof(PatientAdmittedMessage):
            {
                var message = JsonSerializer.Deserialize<PatientAdmittedMessage>(outboxMessage.Payload)
                    ?? throw new InvalidOperationException($"Failed to deserialise {outboxMessage.MessageType}");
                await publishEndpoint.Publish(message, ct);
                break;
            }
            case nameof(PatientDischargedMessage):
            {
                var message = JsonSerializer.Deserialize<PatientDischargedMessage>(outboxMessage.Payload)
                    ?? throw new InvalidOperationException($"Failed to deserialise {outboxMessage.MessageType}");
                await publishEndpoint.Publish(message, ct);
                break;
            }
            default:
                throw new InvalidOperationException(
                    $"Unknown outbox message type: {outboxMessage.MessageType}");
        }
    }
}
