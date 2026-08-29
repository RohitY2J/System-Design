using System.Text.Json;
using HospitalSystem.Application.Common;
using HospitalSystem.Domain.Common;
using HospitalSystem.Domain.Entities;
using HospitalSystem.Domain.Interfaces;
using HospitalSystem.Domain.Outbox;
using HospitalSystem.Domain.ValueObjects;
using MediatR;

namespace HospitalSystem.Application.Commands;

public class AdmitPatientCommandHandler : IRequestHandler<AdmitPatientCommand, Result<Guid>>
{
    private readonly IPatientRepository _patientRepository;
    private readonly IWardRepository _wardRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IOutboxRepository _outboxRepository;

    // IMediator removed — handler no longer publishes directly.
    // Domain events are converted to OutboxMessages and saved in the same transaction.
    // OutboxWorker picks them up and publishes to RabbitMQ asynchronously.
    public AdmitPatientCommandHandler(
        IPatientRepository patientRepository,
        IWardRepository wardRepository,
        IUnitOfWork unitOfWork,
        IOutboxRepository outboxRepository)
    {
        _patientRepository = patientRepository;
        _wardRepository = wardRepository;
        _unitOfWork = unitOfWork;
        _outboxRepository = outboxRepository;
    }

    public async Task<Result<Guid>> Handle(AdmitPatientCommand command, CancellationToken ct)
    {
        // Value Objects validate themselves — no raw string checks here
        var medicareNumber = MedicareNumber.Create(command.MedicareNumber);
        var contactInfo = ContactInfo.Create(command.PhoneNumber, command.Email);

        // Rule: no duplicate Medicare numbers
        var existing = await _patientRepository.GetByMedicareNumberAsync(medicareNumber, ct);
        if (existing is not null)
            return Error.Conflict(
                "Patient.AlreadyExists",
                $"A patient with Medicare number '{command.MedicareNumber}' already exists.");

        // Rule: ward must exist
        var ward = await _wardRepository.GetByIdAsync(command.WardId, ct);
        if (ward is null)
            return Error.NotFound("Ward.NotFound", $"Ward '{command.WardId}' was not found.");

        // Rule: ward must have available beds (Ward enforces this)
        try
        {
            ward.OccupyBed();
        }
        catch (InvalidOperationException ex)
        {
            return Error.Conflict("Ward.Full", ex.Message);
        }

        // Create patient — Patient.Create() validates data and raises PatientAdmittedEvent
        var patient = Patient.Create(
            command.FullName,
            command.DateOfBirth,
            medicareNumber,
            contactInfo,
            command.WardId);

        await _patientRepository.AddAsync(patient, ct);

        // Convert domain events to OutboxMessages — saved in the SAME transaction as the patient
        // OutboxWorker publishes these to RabbitMQ after the transaction commits
        foreach (var domainEvent in patient.DomainEvents)
        {
            // Map domain event to message contract
            // The message carries everything consumers need (MobileNumber, Email, PatientName)
            var messageType = GetMessageType(domainEvent.GetType().Name);
            if (messageType is not null)
            {
                var payload = BuildPayload(domainEvent, patient);
                var outboxMessage = OutboxMessage.Create(messageType, payload);
                await _outboxRepository.AddAsync(outboxMessage, ct);
            }
        }

        // ONE commit — patient + outbox messages saved atomically
        await _unitOfWork.CommitAsync(ct);

        patient.ClearDomainEvents();

        return patient.Id;
    }

    private static string? GetMessageType(string domainEventName) => domainEventName switch
    {
        "PatientAdmittedEvent" => "PatientAdmittedMessage",
        _ => null
    };

    private static string BuildPayload(object domainEvent, Patient patient)
    {
        // Build the message contract from the domain event + any extra data consumers need
        var messageContract = new
        {
            MessageId = Guid.NewGuid(),
            patient.Id,         // PatientId
            PatientName = patient.FullName,
            MobileNumber = patient.ContactInfo.PhoneNumber,
            Email = patient.ContactInfo.Email,
            patient.WardId,
            AdmittedAt = patient.AdmittedAt
        };

        return JsonSerializer.Serialize(messageContract);
    }
}
