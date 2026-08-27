using HospitalSystem.Domain.Common;
using HospitalSystem.Domain.Interfaces;
using MediatR;

namespace HospitalSystem.Application.Queries;

public class GetPatientByIdQueryHandler : IRequestHandler<GetPatientByIdQuery, Result<PatientDto>>
{
    private readonly IPatientRepository _patientRepository;

    public GetPatientByIdQueryHandler(IPatientRepository patientRepository)
    {
        _patientRepository = patientRepository;
    }

    public async Task<Result<PatientDto>> Handle(GetPatientByIdQuery query, CancellationToken ct)
    {
        var patient = await _patientRepository.GetByIdAsync(query.PatientId, ct);

        if (patient is null)
            return Error.NotFound("Patient.NotFound", $"Patient '{query.PatientId}' was not found.");

        return new PatientDto(
            patient.Id,
            patient.FullName,
            patient.DateOfBirth,
            patient.MedicareNumber.Value,
            patient.WardId,
            patient.AdmittedAt);
    }
}
