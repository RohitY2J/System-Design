namespace HospitalSystem.Domain.Events;

public interface IDomainEvent
{
    DateTime OccurredAt { get; }
}
