using HospitalSystem.Domain.Outbox;

namespace HospitalSystem.Domain.Interfaces;

/// <summary>
/// Contract for persisting outbox messages.
/// Implemented in Infrastructure. Used in command handlers.
/// </summary>
public interface IOutboxRepository
{
    Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    Task<List<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken cancellationToken = default);
}
