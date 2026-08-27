namespace HospitalSystem.Domain.Events;

public record PatientDischargedEvent(Guid PatientId, Guid WardId) : IDomainEvent
{
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
