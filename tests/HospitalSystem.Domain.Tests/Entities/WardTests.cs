using FluentAssertions;
using HospitalSystem.Domain.Entities;
using System.Reflection;

namespace HospitalSystem.Domain.Tests.Entities;

public class WardTests
{
    // Ward has no public factory — create via reflection to test domain behaviour
    private static Ward CreateWard(string name, int totalBeds, int occupiedBeds = 0)
    {
        var ward = (Ward)Activator.CreateInstance(typeof(Ward), nonPublic: true)!;

        typeof(Ward).GetProperty(nameof(Ward.Id))!
            .SetValue(ward, Guid.NewGuid());
        typeof(Ward).GetProperty(nameof(Ward.Name))!
            .SetValue(ward, name);
        typeof(Ward).GetProperty(nameof(Ward.TotalBeds))!
            .SetValue(ward, totalBeds);
        typeof(Ward).GetProperty(nameof(Ward.OccupiedBeds))!
            .SetValue(ward, occupiedBeds);

        return ward;
    }

    [Fact]
    public void HasAvailableBed_WhenOccupiedLessThanTotal_ReturnsTrue()
    {
        var ward = CreateWard("ICU", totalBeds: 10, occupiedBeds: 5);

        ward.HasAvailableBed.Should().BeTrue();
    }

    [Fact]
    public void HasAvailableBed_WhenFull_ReturnsFalse()
    {
        var ward = CreateWard("ICU", totalBeds: 5, occupiedBeds: 5);

        ward.HasAvailableBed.Should().BeFalse();
    }

    [Fact]
    public void OccupyBed_WhenBedAvailable_IncreasesOccupiedBeds()
    {
        var ward = CreateWard("ICU", totalBeds: 10, occupiedBeds: 5);

        ward.OccupyBed();

        ward.OccupiedBeds.Should().Be(6);
    }

    [Fact]
    public void OccupyBed_WhenFull_ThrowsInvalidOperationException()
    {
        var ward = CreateWard("ICU", totalBeds: 5, occupiedBeds: 5);

        var act = () => ward.OccupyBed();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*no available beds*");
    }

    [Fact]
    public void FreeBed_ByAssignedDoctor_DecreasesOccupiedBeds()
    {
        var ward = CreateWard("ICU", totalBeds: 10, occupiedBeds: 5);
        var doctorId = Guid.NewGuid();
        ward.AssignDoctor(doctorId);

        ward.FreeBed(doctorId);

        ward.OccupiedBeds.Should().Be(4);
    }

    [Fact]
    public void FreeBed_ByUnassignedDoctor_ThrowsInvalidOperationException()
    {
        var ward = CreateWard("ICU", totalBeds: 10, occupiedBeds: 5);
        var unassignedDoctorId = Guid.NewGuid();

        var act = () => ward.FreeBed(unassignedDoctorId);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*assigned*");
    }

    [Fact]
    public void AssignDoctor_AddsDoctorToList()
    {
        var ward = CreateWard("ICU", totalBeds: 10);
        var doctorId = Guid.NewGuid();

        ward.AssignDoctor(doctorId);

        ward.AssignedDoctorIds.Should().Contain(doctorId);
    }

    [Fact]
    public void AssignDoctor_SameDoctorTwice_DoesNotDuplicate()
    {
        var ward = CreateWard("ICU", totalBeds: 10);
        var doctorId = Guid.NewGuid();

        ward.AssignDoctor(doctorId);
        ward.AssignDoctor(doctorId);

        ward.AssignedDoctorIds.Should().HaveCount(1);
    }
}
