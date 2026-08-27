using HospitalSystem.Application.Common;
using HospitalSystem.Domain.Common;
using MediatR;

namespace HospitalSystem.Application.Commands;

public record AdmitPatientCommand(
    string FullName,
    DateOnly DateOfBirth,
    string MedicareNumber,
    string PhoneNumber,
    string Email,
    Guid WardId) : IRequest<Result<Guid>>, ITransactionalRequest;
