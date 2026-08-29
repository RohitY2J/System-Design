using FluentAssertions;
using HospitalSystem.Application.Queries;
using HospitalSystem.Domain.Common;
using HospitalSystem.Domain.Entities;
using HospitalSystem.Domain.Interfaces;
using HospitalSystem.Domain.ValueObjects;
using NSubstitute;

namespace HospitalSystem.Application.Tests.Queries;

public class GetPatientByIdQueryHandlerTests
{
    private readonly IPatientRepository _patientRepository = Substitute.For<IPatientRepository>();
    private readonly GetPatientByIdQueryHandler _handler;

    public GetPatientByIdQueryHandlerTests()
    {
        _handler = new GetPatientByIdQueryHandler(_patientRepository);
    }

    [Fact]
    public async Task Handle_WhenPatientExists_ReturnsSuccessWithDto()
    {
        var wardId = Guid.NewGuid();
        var patient = Patient.Create(
            "Jane Doe",
            new DateOnly(1985, 6, 15),
            MedicareNumber.Create("0987654321"),
            ContactInfo.Create("0411111111", "jane@hospital.com"),
            wardId);

        _patientRepository.GetByIdAsync(patient.Id, Arg.Any<CancellationToken>())
            .Returns(patient);

        var result = await _handler.Handle(new GetPatientByIdQuery(patient.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.FullName.Should().Be("Jane Doe");
        result.Value.MedicareNumber.Should().Be("0987654321");
        result.Value.WardId.Should().Be(wardId);
    }

    [Fact]
    public async Task Handle_WhenPatientNotFound_ReturnsNotFoundError()
    {
        var patientId = Guid.NewGuid();

        _patientRepository.GetByIdAsync(patientId, Arg.Any<CancellationToken>())
            .Returns((Patient?)null);

        var result = await _handler.Handle(new GetPatientByIdQuery(patientId), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Patient.NotFound");
    }
}
