using FluentAssertions;
using HospitalSystem.Domain.ValueObjects;

namespace HospitalSystem.Domain.Tests.ValueObjects;

public class ContactInfoTests
{
    [Fact]
    public void Create_WithValidPhoneAndEmail_ReturnsInstance()
    {
        var result = ContactInfo.Create("0412345678", "patient@hospital.com");

        result.PhoneNumber.Should().Be("0412345678");
        result.Email.Should().Be("patient@hospital.com");
    }

    [Fact]
    public void Create_WithEmptyPhone_ThrowsArgumentException()
    {
        var act = () => ContactInfo.Create(string.Empty, "patient@hospital.com");

        act.Should().Throw<ArgumentException>()
            .WithMessage("*Phone*");
    }

    [Fact]
    public void Create_WithInvalidEmail_ThrowsArgumentException()
    {
        var act = () => ContactInfo.Create("0412345678", "not-an-email");

        act.Should().Throw<ArgumentException>()
            .WithMessage("*email*");
    }

    [Fact]
    public void TwoInstancesWithSameValues_AreEqual()
    {
        var first = ContactInfo.Create("0412345678", "patient@hospital.com");
        var second = ContactInfo.Create("0412345678", "patient@hospital.com");

        first.Should().Be(second);
    }
}
