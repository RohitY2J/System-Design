using HospitalSystem.Domain.Common;
using MediatR;

namespace HospitalSystem.Application.Queries;

public record GetPatientByIdQuery(Guid PatientId) : IRequest<Result<PatientDto>>;
