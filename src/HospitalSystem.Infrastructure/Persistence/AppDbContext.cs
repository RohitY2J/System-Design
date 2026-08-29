using HospitalSystem.Domain.Entities;
using HospitalSystem.Domain.Outbox;
using HospitalSystem.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Ward> Wards => Set<Ward>();

    /// <summary>
    /// Outbox messages — written in the same transaction as business data (Session 7).
    /// Read by OutboxWorker to publish to RabbitMQ (Session 8).
    /// </summary>
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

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

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.MessageType).IsRequired().HasMaxLength(200);
            entity.Property(o => o.Payload).IsRequired();

            // Index for worker query — only unprocessed messages, ordered by OccurredAt
            entity.HasIndex(o => new { o.ProcessedAt, o.OccurredAt });
        });
    }
}
