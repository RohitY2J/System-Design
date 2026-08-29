using HospitalSystem.Application.Sagas;
using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalSystem.Infrastructure.Sagas;

/// <summary>
/// EF Core mapping for AdmissionSagaState.
/// MassTransit uses this to persist and reload saga state between events.
///
/// Session 9: Every TransitionTo() call saves the updated state row.
/// If the coordinator crashes, it reads this table on restart and continues.
/// </summary>
public class AdmissionSagaStateMap :
    SagaClassMap<AdmissionSagaState>
{
    protected override void Configure(
        EntityTypeBuilder<AdmissionSagaState> entity,
        ModelBuilder model)
    {
        entity.Property(s => s.CurrentState).HasMaxLength(64);
        entity.Property(s => s.PatientName).HasMaxLength(200);
        entity.Property(s => s.MedicareNumber).HasMaxLength(10);
        entity.Property(s => s.CancellationReason).HasMaxLength(500);

        // Index for finding sagas by PatientId (useful for monitoring/debugging)
        entity.HasIndex(s => s.PatientId);
    }
}
