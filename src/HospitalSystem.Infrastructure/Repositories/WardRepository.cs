using HospitalSystem.Domain.Entities;
using HospitalSystem.Domain.Interfaces;
using HospitalSystem.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Infrastructure.Repositories;

public class WardRepository : IWardRepository
{
    private readonly AppDbContext _db;

    public WardRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Ward?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.Wards.FirstOrDefaultAsync(w => w.Id == id, ct);
}
