using HospitalSystem.Domain.Entities;
using HospitalSystem.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Ward> Wards => Set<Ward>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Property(p => p.FullName).IsRequired().HasMaxLength(200);

            // Value Object — stored as a single string column
            entity.Property(p => p.MedicareNumber)
                .HasConversion(
                    v => v.Value,
                    v => MedicareNumber.Create(v))
                .IsRequired()
                .HasMaxLength(10);

            entity.HasIndex(p => p.MedicareNumber).IsUnique();

            // Value Object — stored as two columns
            entity.OwnsOne(p => p.ContactInfo, ci =>
            {
                ci.Property(c => c.PhoneNumber).HasColumnName("PhoneNumber").HasMaxLength(20);
                ci.Property(c => c.Email).HasColumnName("Email").HasMaxLength(200);
            });
        });

        modelBuilder.Entity<Ward>(entity =>
        {
            entity.HasKey(w => w.Id);
            entity.Property(w => w.Name).IsRequired().HasMaxLength(100);
        });
    }
}
