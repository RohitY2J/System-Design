using FluentAssertions;
using HospitalSystem.Domain.Entities;
using HospitalSystem.Domain.Events;
using HospitalSystem.Domain.ValueObjects;

namespace HospitalSystem.Domain.Tests.Entities;

public class PatientTests
{
    // Helpers to reduce repetition
    private static MedicareNumber ValidMedicare() => MedicareNumber.Create("1234567890");
    private static ContactInfo ValidContact() => ContactInfo.Create("0412345678", "p@hospital.com");
    private static DateOnly ValidDob() => new(1990, 1, 1);
    private static Guid ValidWardId() => Guid.NewGuid();

    [Fact]
    public void Create_WithValidData_ReturnsPatient()
    {
        var patient = Patient.Create("John Smith", ValidDob(), ValidMedicare(), ValidContact(), ValidWardId());

        patient.FullName.Should().Be("John Smith");
        patient.DischargedAt.Should().BeNull();
    }

    [Fact]
    public void Create_WithEmptyFullName_ThrowsArgumentException()
    {
        var act = () => Patient.Create(string.Empty, ValidDob(), ValidMedicare(), ValidContact(), ValidWardId());

        act.Should().Throw<ArgumentException>()
            .WithMessage("*Full name*");
    }

    [Fact]
    public void Create_WithFutureDateOfBirth_ThrowsArgumentException()
    {
        var futureDob = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        var act = () => Patient.Create("John Smith", futureDob, ValidMedicare(), ValidContact(), ValidWardId());

        act.Should().Throw<ArgumentException>()
            .WithMessage("*past*");
    }

    [Fact]
    public void Create_RaisesPatientAdmittedDomainEvent()
    {
        var patient = Patient.Create("John Smith", ValidDob(), ValidMedicare(), ValidContact(), ValidWardId());

        patient.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<PatientAdmittedEvent>();
    }

    [Fact]
    public void Create_PatientAdmittedEvent_ContainsCorrectPatientId()
    {
        var wardId = ValidWardId();
        var patient = Patient.Create("John Smith", ValidDob(), ValidMedicare(), ValidContact(), wardId);

        var evt = patient.DomainEvents.Single() as PatientAdmittedEvent;
        evt!.PatientId.Should().Be(patient.Id);
        evt.WardId.Should().Be(wardId);
    }

    [Fact]
    public void Discharge_WithValidNote_SetsDischargedAt()
    {
        var patient = Patient.Create("John Smith", ValidDob(), ValidMedicare(), ValidContact(), ValidWardId());
        patient.ClearDomainEvents();

        patient.Discharge("Patient recovered.");

        patient.DischargedAt.Should().NotBeNull();
        patient.DischargeNote.Should().Be("Patient recovered.");
    }

    [Fact]
    public void Discharge_RaisesPatientDischargedDomainEvent()
    {
        var patient = Patient.Create("John Smith", ValidDob(), ValidMedicare(), ValidContact(), ValidWardId());
        patient.ClearDomainEvents();

        patient.Discharge("Patient recovered.");

        patient.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<PatientDischargedEvent>();
    }

    [Fact]
    public void Discharge_WhenAlreadyDischarged_ThrowsInvalidOperationException()
    {
        var patient = Patient.Create("John Smith", ValidDob(), ValidMedicare(), ValidContact(), ValidWardId());
        patient.Discharge("First discharge.");

        var act = () => patient.Discharge("Second discharge.");

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*already been discharged*");
    }

    [Fact]
    public void Discharge_WithEmptyNote_ThrowsArgumentException()
    {
        var patient = Patient.Create("John Smith", ValidDob(), ValidMedicare(), ValidContact(), ValidWardId());

        var act = () => patient.Discharge(string.Empty);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*Discharge note*");
    }

    [Fact]
    public void ChangeWard_WhenNotDischarged_UpdatesWardId()
    {
        var patient = Patient.Create("John Smith", ValidDob(), ValidMedicare(), ValidContact(), ValidWardId());
        var newWardId = Guid.NewGuid();

        patient.ChangeWard(newWardId);

        patient.WardId.Should().Be(newWardId);
    }

    [Fact]
    public void ChangeWard_WhenAlreadyDischarged_ThrowsInvalidOperationException()
    {
        var patient = Patient.Create("John Smith", ValidDob(), ValidMedicare(), ValidContact(), ValidWardId());
        patient.Discharge("Recovered.");

        var act = () => patient.ChangeWard(Guid.NewGuid());

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*discharged*");
    }

    [Fact]
    public void ClearDomainEvents_RemovesAllEvents()
    {
        var patient = Patient.Create("John Smith", ValidDob(), ValidMedicare(), ValidContact(), ValidWardId());

        patient.ClearDomainEvents();

        patient.DomainEvents.Should().BeEmpty();
    }
}
