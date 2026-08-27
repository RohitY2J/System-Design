namespace HospitalSystem.Domain.Entities;

public class Ward
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int TotalBeds { get; private set; }
    public int OccupiedBeds { get; private set; }

    private readonly List<Guid> _assignedDoctorIds = new();
    public IReadOnlyList<Guid> AssignedDoctorIds => _assignedDoctorIds.AsReadOnly();

    private Ward() { }

    public bool HasAvailableBed => OccupiedBeds < TotalBeds;

    public void OccupyBed()
    {
        if (!HasAvailableBed)
            throw new InvalidOperationException($"Ward '{Name}' has no available beds.");

        OccupiedBeds++;
    }

    public void FreeBed(Guid dischargingDoctorId)
    {
        if (!_assignedDoctorIds.Contains(dischargingDoctorId))
            throw new InvalidOperationException("Only a doctor assigned to this ward can discharge patients.");

        if (OccupiedBeds == 0)
            throw new InvalidOperationException("No occupied beds to free.");

        OccupiedBeds--;
    }

    public void AssignDoctor(Guid doctorId)
    {
        if (!_assignedDoctorIds.Contains(doctorId))
            _assignedDoctorIds.Add(doctorId);
    }
}
