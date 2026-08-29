namespace HospitalSystem.Contracts.Messages.Saga;

// ─── Commands (Coordinator → Service) ────────────────────────────────────────
// Commands tell a service to DO something.
// Each carries CorrelationId — ties it back to the saga instance.

public record AssignWardCommandMessage
{
    public Guid CorrelationId { get; init; }
    public Guid PatientId { get; init; }
    public Guid WardId { get; init; }
}

public record AssignDoctorCommandMessage
{
    public Guid CorrelationId { get; init; }
    public Guid PatientId { get; init; }
    public Guid WardId { get; init; }
}

public record CheckInsuranceCommandMessage
{
    public Guid CorrelationId { get; init; }
    public Guid PatientId { get; init; }
    public string MedicareNumber { get; init; } = string.Empty;
}

public record CreateBillingRecordCommandMessage
{
    public Guid CorrelationId { get; init; }
    public Guid PatientId { get; init; }
    public DateTime AdmittedAt { get; init; }
}

// ─── Compensation Commands (Coordinator → Service) ───────────────────────────
// Sent when a step fails — undo already-completed steps.

public record UnassignDoctorCommandMessage
{
    public Guid CorrelationId { get; init; }
    public Guid PatientId { get; init; }
    public Guid DoctorId { get; init; }
}

public record ReleaseWardCommandMessage
{
    public Guid CorrelationId { get; init; }
    public Guid PatientId { get; init; }
    public Guid WardId { get; init; }
}

// ─── Events (Service → Coordinator) ──────────────────────────────────────────
// Events report what happened. CorrelationId routes them to the correct saga instance.

public record PatientAdmissionRequestedMessage
{
    public Guid CorrelationId { get; init; } = Guid.NewGuid();
    public Guid PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public string MedicareNumber { get; init; } = string.Empty;
    public string MobileNumber { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public Guid WardId { get; init; }
}

public record WardAssignedMessage
{
    public Guid CorrelationId { get; init; }
    public Guid PatientId { get; init; }
    public Guid WardId { get; init; }
}

public record DoctorAssignedMessage
{
    public Guid CorrelationId { get; init; }
    public Guid PatientId { get; init; }
    public Guid DoctorId { get; init; }
}

public record InsuranceApprovedMessage
{
    public Guid CorrelationId { get; init; }
    public Guid PatientId { get; init; }
}

public record InsuranceDeniedMessage
{
    public Guid CorrelationId { get; init; }
    public Guid PatientId { get; init; }
    public string Reason { get; init; } = string.Empty;
}

public record BillingRecordCreatedMessage
{
    public Guid CorrelationId { get; init; }
    public Guid PatientId { get; init; }
}

// ─── Timeout Message ──────────────────────────────────────────────────────────
// Scheduled by MassTransit. Fires after a fixed duration if no response received.

public record InsuranceCheckTimeoutMessage
{
    public Guid CorrelationId { get; init; }
}
