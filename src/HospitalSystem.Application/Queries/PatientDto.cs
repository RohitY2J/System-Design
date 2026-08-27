namespace HospitalSystem.Application.Queries;

public record PatientDto(
    Guid Id,
    string FullName,
    DateOnly DateOfBirth,
    string MedicareNumber,
    Guid WardId,
    DateTime AdmittedAt);
