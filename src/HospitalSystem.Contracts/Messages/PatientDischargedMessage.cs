namespace HospitalSystem.Contracts.Messages;

/// <summary>
/// Message contract for patient discharge events.
/// </summary>
public record PatientDischargedMessage
{
    public Guid MessageId { get; init; } = Guid.NewGuid();
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public Guid WardId { get; init; }
    public string DischargeNote { get; init; } = string.Empty;
    public DateTime DischargedAt { get; init; }
}
