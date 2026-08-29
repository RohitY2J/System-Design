namespace HospitalSystem.Contracts.Messages;

/// <summary>
/// Message contract for patient admission events.
/// Lives in the Contracts project — shared between all services.
/// 
/// Design rules:
/// - Carry everything consumers need (no DB queries in consumers)
/// - All new fields must be nullable for backwards compatibility
/// - Never rename or remove fields without a migration plan
/// </summary>
public record PatientAdmittedMessage
{
    public Guid MessageId { get; init; } = Guid.NewGuid();
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public string MobileNumber { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public Guid WardId { get; init; }
    public DateTime AdmittedAt { get; init; }
}
