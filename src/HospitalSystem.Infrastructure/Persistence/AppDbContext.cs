using HospitalSystem.Application.Sagas;
using HospitalSystem.Domain.Entities;
using HospitalSystem.Domain.ValueObjects;
using HospitalSystem.Infrastructure.Sagas;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;
using DomainOutboxMessage = HospitalSystem.Domain.Outbox.OutboxMessage;

namespace HospitalSystem.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Ward> Wards => Set<Ward>();

    /// <summary>Outbox messages — Session 7+8.</summary>
    public DbSet<DomainOutboxMessage> OutboxMessages => Set<DomainOutboxMessage>();

    /// <summary>
    /// Saga state — Session 9.
    /// Persisted by MassTransit after every state transition.
    /// Each row = one in-flight admission workflow instance.
    /// </summary>
    public DbSet<AdmissionSagaState> AdmissionSagaStates => Set<AdmissionSagaState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.FullName).IsRequired().HasMaxLength(200);

            entity.Property(p => p.MedicareNumber)
                .HasConversion(
                    v => v.Value,
                    v => MedicareNumber.Create(v))
                .IsRequired()
                .HasMaxLength(10);

            entity.HasIndex(p => p.MedicareNumber).IsUnique();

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

        modelBuilder.Entity<DomainOutboxMessage>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.MessageType).IsRequired().HasMaxLength(200);
            entity.Property(o => o.Payload).IsRequired();
            entity.HasIndex(o => new { o.ProcessedAt, o.OccurredAt });
        });

        // Session 9 — Saga state table configuration
        // SagaClassMap.Configure only takes EntityTypeBuilder — let MassTransit handle full configuration
        modelBuilder.Entity<AdmissionSagaState>(entity =>
        {
            entity.HasKey(s => s.CorrelationId);
            entity.Property(s => s.CurrentState).HasMaxLength(64);
            entity.Property(s => s.PatientName).HasMaxLength(200);
            entity.Property(s => s.MedicareNumber).HasMaxLength(10);
            entity.Property(s => s.CancellationReason).HasMaxLength(500);
            entity.HasIndex(s => s.PatientId);
        });
    }
}
