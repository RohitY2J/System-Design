using FluentAssertions;
using HospitalSystem.Domain.Common;

namespace HospitalSystem.Domain.Tests.Common;

public class ResultTests
{
    [Fact]
    public void Success_IsSuccessTrue_IsFailureFalse()
    {
        var result = Result<string>.Success("hello");

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Value.Should().Be("hello");
    }

    [Fact]
    public void Failure_IsSuccessFalse_IsFailureTrue()
    {
        var error = Error.NotFound("Test.NotFound", "Not found.");
        var result = Result<string>.Failure(error);

        result.IsFailure.Should().BeTrue();
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(error);
    }

    [Fact]
    public void ImplicitConversionFromValue_CreatesSuccessResult()
    {
        Result<int> result = 42;

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void ImplicitConversionFromError_CreatesFailureResult()
    {
        Result<int> result = Error.NotFound("X.NotFound", "Not found.");

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public void Error_NotFound_HasCorrectType()
    {
        var error = Error.NotFound("Ward.NotFound", "Ward not found.");

        error.Type.Should().Be(ErrorType.NotFound);
        error.Code.Should().Be("Ward.NotFound");
    }

    [Fact]
    public void Error_Conflict_HasCorrectType()
    {
        var error = Error.Conflict("Patient.AlreadyExists", "Already exists.");

        error.Type.Should().Be(ErrorType.Conflict);
    }

    [Fact]
    public void Error_Validation_HasCorrectType()
    {
        var error = Error.Validation("Name.Required", "Name is required.");

        error.Type.Should().Be(ErrorType.Validation);
    }
}
