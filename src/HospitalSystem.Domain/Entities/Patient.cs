using HospitalSystem.Domain.Events;
using HospitalSystem.Domain.ValueObjects;

namespace HospitalSystem.Domain.Entities;

public class Patient
{
    public Guid Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public DateOnly DateOfBirth { get; private set; }
    public MedicareNumber MedicareNumber { get; private set; } = null!;
    public ContactInfo ContactInfo { get; private set; } = null!;
    public Guid WardId { get; private set; }
    public DateTime AdmittedAt { get; private set; }
    public DateTime? DischargedAt { get; private set; }
    public string? DischargeNote { get; private set; }

    private readonly List<IDomainEvent> _domainEvents = new();
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    private Patient() { }

    public static Patient Create(
        string fullName,
        DateOnly dateOfBirth,
        MedicareNumber medicareNumber,
        ContactInfo contactInfo,
        Guid wardId)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Full name is required.", nameof(fullName));

        if (dateOfBirth >= DateOnly.FromDateTime(DateTime.Today))
            throw new ArgumentException("Date of birth must be in the past.", nameof(dateOfBirth));

        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            DateOfBirth = dateOfBirth,
            MedicareNumber = medicareNumber,
            ContactInfo = contactInfo,
            WardId = wardId,
            AdmittedAt = DateTime.UtcNow
        };

        patient._domainEvents.Add(new PatientAdmittedEvent(patient.Id, wardId));

        return patient;
    }

    public void Discharge(string dischargeNote)
    {
        if (DischargedAt.HasValue)
            throw new InvalidOperationException("Patient has already been discharged.");

        if (string.IsNullOrWhiteSpace(dischargeNote))
            throw new ArgumentException("Discharge note is required.", nameof(dischargeNote));

        DischargedAt = DateTime.UtcNow;
        DischargeNote = dischargeNote;

        _domainEvents.Add(new PatientDischargedEvent(Id, WardId));
    }

    public void ChangeWard(Guid newWardId)
    {
        if (DischargedAt.HasValue)
            throw new InvalidOperationException("Cannot transfer a discharged patient.");

        WardId = newWardId;
    }

    public void UpdateContactInfo(ContactInfo newContactInfo)
    {
        ContactInfo = newContactInfo
            ?? throw new ArgumentNullException(nameof(newContactInfo));
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
