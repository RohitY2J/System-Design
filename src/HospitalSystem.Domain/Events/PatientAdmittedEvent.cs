namespace HospitalSystem.Domain.Events;

public record PatientAdmittedEvent(Guid PatientId, Guid WardId) : IDomainEvent
{
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
