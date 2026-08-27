using HospitalSystem.Domain.Entities;
using HospitalSystem.Domain.ValueObjects;

namespace HospitalSystem.Domain.Interfaces;

/// <summary>
/// Defines the contract for persisting and retrieving Patient entities.
/// </summary>
public interface IPatientRepository
{
    Task<Patient?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Patient?> GetByMedicareNumberAsync(MedicareNumber medicareNumber, CancellationToken cancellationToken = default);
    Task AddAsync(Patient patient, CancellationToken cancellationToken = default);
}
