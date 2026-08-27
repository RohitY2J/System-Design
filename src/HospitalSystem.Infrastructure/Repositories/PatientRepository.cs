using HospitalSystem.Domain.Entities;
using HospitalSystem.Domain.Interfaces;
using HospitalSystem.Domain.ValueObjects;
using HospitalSystem.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Infrastructure.Repositories;

public class PatientRepository : IPatientRepository
{
    private readonly AppDbContext _db;

    public PatientRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Patient?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.Patients.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<Patient?> GetByMedicareNumberAsync(MedicareNumber medicareNumber, CancellationToken ct = default)
        => await _db.Patients.FirstOrDefaultAsync(p => p.MedicareNumber == medicareNumber, ct);

    public async Task AddAsync(Patient patient, CancellationToken ct = default)
        => await _db.Patients.AddAsync(patient, ct);
}
