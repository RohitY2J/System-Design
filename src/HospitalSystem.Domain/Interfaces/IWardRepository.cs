using HospitalSystem.Domain.Entities;

namespace HospitalSystem.Domain.Interfaces;

/// <summary>
/// Defines the contract for retrieving Ward entities.
/// </summary>
public interface IWardRepository
{
    Task<Ward?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
