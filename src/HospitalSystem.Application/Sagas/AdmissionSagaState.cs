using MassTransit;

namespace HospitalSystem.Application.Sagas;

/// <summary>
/// Holds the state of one patient admission saga instance.
/// Persisted to the database by MassTransit after every state transition.
/// CorrelationId ties all events and commands for this admission together.
/// 
/// Session 9: Every saga instance is just a database row between events.
/// No thread is blocked while waiting — state survives app restarts.
/// </summary>
public class AdmissionSagaState : SagaStateMachineInstance
{
    /// <summary>
    /// Unique identifier for this saga instance.
    /// EVERY message in this saga must carry this ID so MassTransit
    /// can route it to the correct instance.
    /// Missing CorrelationId = saga stuck silently with no error.
    /// </summary>
    public Guid CorrelationId { get; set; }

    /// <summary>Current state name — e.g. "WardAssigning", "Completed".</summary>
    public string CurrentState { get; set; } = string.Empty;

    // ─── Patient data captured at saga start ──────────────────────────────────
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string MedicareNumber { get; set; } = string.Empty;
    public Guid WardId { get; set; }

    // ─── Filled in as steps complete ─────────────────────────────────────────
    // Null until DoctorAssigned event received — needed for compensation
    public Guid? DoctorId { get; set; }

    // ─── Timeout token ────────────────────────────────────────────────────────
    // MassTransit uses this to cancel the scheduled timeout when not needed
    public Guid? InsuranceCheckTimeoutTokenId { get; set; }

    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? CancellationReason { get; set; }
}
