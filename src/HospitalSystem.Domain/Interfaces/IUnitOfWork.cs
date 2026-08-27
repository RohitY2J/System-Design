namespace HospitalSystem.Domain.Interfaces;

/// <summary>
/// Represents a unit of work — commit all tracked changes as a single transaction.
/// </summary>
public interface IUnitOfWork
{
    Task<int> CommitAsync(CancellationToken cancellationToken = default);
}
