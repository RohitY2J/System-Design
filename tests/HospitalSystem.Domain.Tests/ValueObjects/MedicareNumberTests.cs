using FluentAssertions;
using HospitalSystem.Domain.ValueObjects;

namespace HospitalSystem.Domain.Tests.ValueObjects;

public class MedicareNumberTests
{
    [Fact]
    public void Create_WithValid10CharAlphanumeric_ReturnsInstance()
    {
        var result = MedicareNumber.Create("1234567890");

        result.Value.Should().Be("1234567890");
    }

    [Fact]
    public void Create_WithEmptyString_ThrowsArgumentException()
    {
        var act = () => MedicareNumber.Create(string.Empty);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*required*");
    }

    [Fact]
    public void Create_WithLessThan10Characters_ThrowsArgumentException()
    {
        var act = () => MedicareNumber.Create("123456789");

        act.Should().Throw<ArgumentException>()
            .WithMessage("*10*");
    }

    [Fact]
    public void Create_WithMoreThan10Characters_ThrowsArgumentException()
    {
        var act = () => MedicareNumber.Create("12345678901");

        act.Should().Throw<ArgumentException>()
            .WithMessage("*10*");
    }

    [Fact]
    public void Create_WithSpecialCharacters_ThrowsArgumentException()
    {
        var act = () => MedicareNumber.Create("123456789!");

        act.Should().Throw<ArgumentException>()
            .WithMessage("*alphanumeric*");
    }

    [Fact]
    public void TwoInstancesWithSameValue_AreEqual()
    {
        // Value Objects — equality by value, not reference
        var first = MedicareNumber.Create("1234567890");
        var second = MedicareNumber.Create("1234567890");

        first.Should().Be(second);
    }

    [Fact]
    public void TwoInstancesWithDifferentValues_AreNotEqual()
    {
        var first = MedicareNumber.Create("1234567890");
        var second = MedicareNumber.Create("0987654321");

        first.Should().NotBe(second);
    }

    [Fact]
    public void ToString_ReturnsUnderlyingValue()
    {
        var medicare = MedicareNumber.Create("1234567890");

        medicare.ToString().Should().Be("1234567890");
    }
}
