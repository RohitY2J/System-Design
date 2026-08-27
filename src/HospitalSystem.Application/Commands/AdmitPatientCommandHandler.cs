using HospitalSystem.Domain.Common;
using HospitalSystem.Domain.Entities;
using HospitalSystem.Domain.Interfaces;
using HospitalSystem.Domain.ValueObjects;
using MediatR;

namespace HospitalSystem.Application.Commands;

public class AdmitPatientCommandHandler : IRequestHandler<AdmitPatientCommand, Result<Guid>>
{
    private readonly IPatientRepository _patientRepository;
    private readonly IWardRepository _wardRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMediator _mediator;

    public AdmitPatientCommandHandler(
        IPatientRepository patientRepository,
        IWardRepository wardRepository,
        IUnitOfWork unitOfWork,
        IMediator mediator)
    {
        _patientRepository = patientRepository;
        _wardRepository = wardRepository;
        _unitOfWork = unitOfWork;
        _mediator = mediator;
    }

    public async Task<Result<Guid>> Handle(AdmitPatientCommand command, CancellationToken ct)
    {
        var medicareNumber = MedicareNumber.Create(command.MedicareNumber);
        var contactInfo = ContactInfo.Create(command.PhoneNumber, command.Email);

        var existing = await _patientRepository.GetByMedicareNumberAsync(medicareNumber, ct);
        if (existing is not null)
            return Error.Conflict(
                "Patient.AlreadyExists",
                $"A patient with Medicare number '{command.MedicareNumber}' already exists.");

        var ward = await _wardRepository.GetByIdAsync(command.WardId, ct);
        if (ward is null)
            return Error.NotFound("Ward.NotFound", $"Ward '{command.WardId}' was not found.");

        try
        {
            ward.OccupyBed();
        }
        catch (InvalidOperationException ex)
        {
            return Error.Conflict("Ward.Full", ex.Message);
        }

        var patient = Patient.Create(
            command.FullName,
            command.DateOfBirth,
            medicareNumber,
            contactInfo,
            command.WardId);

        await _patientRepository.AddAsync(patient, ct);
        await _unitOfWork.CommitAsync(ct);

        foreach (var domainEvent in patient.DomainEvents)
            await _mediator.Publish(domainEvent, ct);

        patient.ClearDomainEvents();

        return patient.Id;
    }
}
