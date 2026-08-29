using HospitalSystem.Domain.Interfaces;
using HospitalSystem.Domain.Outbox;
using HospitalSystem.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Infrastructure.Repositories;

public class OutboxRepository : IOutboxRepository
{
    private readonly AppDbContext _db;

    public OutboxRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(OutboxMessage message, CancellationToken ct = default)
        => await _db.OutboxMessages.AddAsync(message, ct);

    /// <summary>
    /// Returns pending messages eligible for processing.
    /// Ordered by OccurredAt to preserve event ordering.
    /// </summary>
    public async Task<List<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken ct = default)
        => await _db.OutboxMessages
            .Where(m => m.ProcessedAt == null
                     && m.RetryCount < OutboxMessage.MaxRetries
                     && (m.LockedUntil == null || m.LockedUntil < DateTime.UtcNow))
            .OrderBy(m => m.OccurredAt)
            .Take(batchSize)
            .ToListAsync(ct);
}
