using FluentAssertions;
using HospitalSystem.Application.Commands;
using HospitalSystem.Domain.Common;
using HospitalSystem.Domain.Entities;
using HospitalSystem.Domain.Interfaces;
using HospitalSystem.Domain.Outbox;
using HospitalSystem.Domain.ValueObjects;
using NSubstitute;
using System.Reflection;

namespace HospitalSystem.Application.Tests.Commands;

public class AdmitPatientCommandHandlerTests
{
    private readonly IPatientRepository _patientRepository = Substitute.For<IPatientRepository>();
    private readonly IWardRepository _wardRepository = Substitute.For<IWardRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IOutboxRepository _outboxRepository = Substitute.For<IOutboxRepository>();

    private readonly AdmitPatientCommandHandler _handler;

    public AdmitPatientCommandHandlerTests()
    {
        _handler = new AdmitPatientCommandHandler(
            _patientRepository,
            _wardRepository,
            _unitOfWork,
            _outboxRepository);
    }

    private static Ward CreateAvailableWard()
    {
        var ward = (Ward)Activator.CreateInstance(typeof(Ward), nonPublic: true)!;
        typeof(Ward).GetProperty(nameof(Ward.Id))!.SetValue(ward, Guid.NewGuid());
        typeof(Ward).GetProperty(nameof(Ward.Name))!.SetValue(ward, "ICU");
        typeof(Ward).GetProperty(nameof(Ward.TotalBeds))!.SetValue(ward, 10);
        typeof(Ward).GetProperty(nameof(Ward.OccupiedBeds))!.SetValue(ward, 0);
        return ward;
    }

    private static Ward CreateFullWard()
    {
        var ward = (Ward)Activator.CreateInstance(typeof(Ward), nonPublic: true)!;
        typeof(Ward).GetProperty(nameof(Ward.Id))!.SetValue(ward, Guid.NewGuid());
        typeof(Ward).GetProperty(nameof(Ward.Name))!.SetValue(ward, "ICU");
        typeof(Ward).GetProperty(nameof(Ward.TotalBeds))!.SetValue(ward, 5);
        typeof(Ward).GetProperty(nameof(Ward.OccupiedBeds))!.SetValue(ward, 5);
        return ward;
    }

    private static AdmitPatientCommand ValidCommand(Guid? wardId = null) => new(
        FullName: "John Smith",
        DateOfBirth: new DateOnly(1990, 1, 1),
        MedicareNumber: "1234567890",
        PhoneNumber: "0412345678",
        Email: "john@hospital.com",
        WardId: wardId ?? Guid.NewGuid());

    [Fact]
    public async Task Handle_WithValidCommand_ReturnsSuccessWithPatientId()
    {
        var ward = CreateAvailableWard();
        var command = ValidCommand(ward.Id);

        _patientRepository.GetByMedicareNumberAsync(Arg.Any<MedicareNumber>(), Arg.Any<CancellationToken>())
            .Returns((Patient?)null);
        _wardRepository.GetByIdAsync(ward.Id, Arg.Any<CancellationToken>())
            .Returns(ward);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Handle_WithValidCommand_WritesOutboxMessage()
    {
        // Session 7+8 — handler writes to outbox instead of publishing directly
        var ward = CreateAvailableWard();
        var command = ValidCommand(ward.Id);

        _patientRepository.GetByMedicareNumberAsync(Arg.Any<MedicareNumber>(), Arg.Any<CancellationToken>())
            .Returns((Patient?)null);
        _wardRepository.GetByIdAsync(ward.Id, Arg.Any<CancellationToken>())
            .Returns(ward);

        await _handler.Handle(command, CancellationToken.None);

        // Outbox message written for PatientAdmittedEvent
        await _outboxRepository.Received(1).AddAsync(
            Arg.Any<OutboxMessage>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenPatientAlreadyExists_ReturnsConflictError()
    {
        var ward = CreateAvailableWard();
        var command = ValidCommand(ward.Id);

        var existingPatient = Patient.Create(
            "Existing Patient",
            new DateOnly(1985, 1, 1),
            MedicareNumber.Create("1234567890"),
            ContactInfo.Create("0411111111", "existing@hospital.com"),
            ward.Id);

        _patientRepository.GetByMedicareNumberAsync(Arg.Any<MedicareNumber>(), Arg.Any<CancellationToken>())
            .Returns(existingPatient);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Patient.AlreadyExists");
    }

    [Fact]
    public async Task Handle_WhenWardNotFound_ReturnsNotFoundError()
    {
        var command = ValidCommand();

        _patientRepository.GetByMedicareNumberAsync(Arg.Any<MedicareNumber>(), Arg.Any<CancellationToken>())
            .Returns((Patient?)null);
        _wardRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Ward?)null);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Ward.NotFound");
    }

    [Fact]
    public async Task Handle_WhenWardIsFull_ReturnsConflictError()
    {
        var ward = CreateFullWard();
        var command = ValidCommand(ward.Id);

        _patientRepository.GetByMedicareNumberAsync(Arg.Any<MedicareNumber>(), Arg.Any<CancellationToken>())
            .Returns((Patient?)null);
        _wardRepository.GetByIdAsync(ward.Id, Arg.Any<CancellationToken>())
            .Returns(ward);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Ward.Full");
    }

    [Fact]
    public async Task Handle_OnSuccess_CallsCommitAsyncOnce()
    {
        var ward = CreateAvailableWard();
        var command = ValidCommand(ward.Id);

        _patientRepository.GetByMedicareNumberAsync(Arg.Any<MedicareNumber>(), Arg.Any<CancellationToken>())
            .Returns((Patient?)null);
        _wardRepository.GetByIdAsync(ward.Id, Arg.Any<CancellationToken>())
            .Returns(ward);

        await _handler.Handle(command, CancellationToken.None);

        // Exactly ONE commit — patient + outbox messages in same transaction
        await _unitOfWork.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenWardNotFound_DoesNotCommit()
    {
        var command = ValidCommand();

        _patientRepository.GetByMedicareNumberAsync(Arg.Any<MedicareNumber>(), Arg.Any<CancellationToken>())
            .Returns((Patient?)null);
        _wardRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Ward?)null);

        await _handler.Handle(command, CancellationToken.None);

        await _unitOfWork.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }
}
