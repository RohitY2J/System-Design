namespace HospitalSystem.Domain.Outbox;

/// <summary>
/// Represents a domain event that needs to be published to the message broker.
/// Saved in the same database transaction as the business data (Session 7 — Outbox Pattern).
/// A background worker reads these and publishes them to RabbitMQ via MassTransit.
/// </summary>
public class OutboxMessage
{
    public Guid Id { get; private set; }

    /// <summary>The fully-qualified message type name — used to deserialise the payload.</summary>
    public string MessageType { get; private set; } = string.Empty;

    /// <summary>JSON-serialised message contract payload.</summary>
    public string Payload { get; private set; } = string.Empty;

    /// <summary>When the domain event occurred.</summary>
    public DateTime OccurredAt { get; private set; }

    /// <summary>Null = not yet processed. Set by MarkProcessed().</summary>
    public DateTime? ProcessedAt { get; private set; }

    /// <summary>Number of delivery attempts. Used to stop retrying after MaxRetries.</summary>
    public int RetryCount { get; private set; }

    /// <summary>Last error message from a failed delivery attempt.</summary>
    public string? Error { get; private set; }

    /// <summary>
    /// Optimistic lock for multi-instance deployments.
    /// Worker sets this before processing — prevents two workers picking up the same message.
    /// </summary>
    public DateTime? LockedUntil { get; private set; }

    public const int MaxRetries = 5;

    private OutboxMessage() { }

    public static OutboxMessage Create(string messageType, string payload)
        => new()
        {
            Id = Guid.NewGuid(),
            MessageType = messageType,
            Payload = payload,
            OccurredAt = DateTime.UtcNow,
            RetryCount = 0
        };

    /// <summary>Called by the worker after successful delivery.</summary>
    public void MarkProcessed()
    {
        ProcessedAt = DateTime.UtcNow;
        LockedUntil = null;
        Error = null;
    }

    /// <summary>Called by the worker after a failed delivery attempt.</summary>
    public void MarkFailed(string error)
    {
        RetryCount++;
        Error = error;
        LockedUntil = null;
        // ProcessedAt stays null — worker will retry (up to MaxRetries)
    }

    /// <summary>
    /// Claims this message for processing.
    /// Prevents other worker instances from picking it up simultaneously.
    /// </summary>
    public void Lock(DateTime until)
        => LockedUntil = until;

    public bool IsEligibleForProcessing()
        => ProcessedAt == null
        && RetryCount < MaxRetries
        && (LockedUntil == null || LockedUntil < DateTime.UtcNow);
}
