using HospitalSystem.Contracts.Messages.Saga;
using MassTransit;

namespace HospitalSystem.Application.Sagas;

/// <summary>
/// Orchestration saga for the Patient Admission Workflow.
///
/// Steps:
///   1. Ward assignment     (HospitalSystem.API)
///   2. Doctor assignment   (DoctorService)
///   3. Insurance check     (InsuranceService)
///   4. Billing record      (BillingService)
///
/// On failure at any step — compensating actions undo completed steps.
/// State is persisted after EVERY transition — survives coordinator crashes.
///
/// Session 9 connection to previous sessions:
///   - Session 2 (Unit of Work): each TransitionTo() = one atomic DB write
///   - Session 7 (Outbox): saga coordinator uses Outbox to send commands reliably
///   - Session 8 (MassTransit): commands/events travel via RabbitMQ
/// </summary>
public class AdmissionSagaMachine : MassTransitStateMachine<AdmissionSagaState>
{
    // ─── States ───────────────────────────────────────────────────────────────
    public State WardAssigning { get; private set; } = null!;
    public State DoctorAssigning { get; private set; } = null!;
    public State InsuranceChecking { get; private set; } = null!;
    public State BillingCreating { get; private set; } = null!;
    public State Compensating { get; private set; } = null!;
    public State Completed { get; private set; } = null!;
    public State Cancelled { get; private set; } = null!;

    // ─── Events ───────────────────────────────────────────────────────────────
    public Event<PatientAdmissionRequestedMessage> AdmissionRequested { get; private set; } = null!;
    public Event<WardAssignedMessage> WardAssigned { get; private set; } = null!;
    public Event<DoctorAssignedMessage> DoctorAssigned { get; private set; } = null!;
    public Event<InsuranceApprovedMessage> InsuranceApproved { get; private set; } = null!;
    public Event<InsuranceDeniedMessage> InsuranceDenied { get; private set; } = null!;
    public Event<BillingRecordCreatedMessage> BillingRecordCreated { get; private set; } = null!;

    // ─── Scheduled timeout ────────────────────────────────────────────────────
    // Fires after 10 minutes if InsuranceChecking never receives a response.
    // Prevents saga from being stuck forever if InsuranceService goes down.
    public Schedule<AdmissionSagaState, InsuranceCheckTimeoutMessage> InsuranceCheckTimeout { get; private set; } = null!;

    public AdmissionSagaMachine()
    {
        // CorrelationId ties all events to the same saga instance.
        // EVERY message must carry this ID — missing ID = saga stuck silently.
        Event(() => AdmissionRequested, x => x.CorrelateById(m => m.Message.CorrelationId));
        Event(() => WardAssigned, x => x.CorrelateById(m => m.Message.CorrelationId));
        Event(() => DoctorAssigned, x => x.CorrelateById(m => m.Message.CorrelationId));
        Event(() => InsuranceApproved, x => x.CorrelateById(m => m.Message.CorrelationId));
        Event(() => InsuranceDenied, x => x.CorrelateById(m => m.Message.CorrelationId));
        Event(() => BillingRecordCreated, x => x.CorrelateById(m => m.Message.CorrelationId));

        // Schedule timeout — fires after 10 minutes in InsuranceChecking state
        Schedule(() => InsuranceCheckTimeout,
            state => state.InsuranceCheckTimeoutTokenId,
            s =>
            {
                s.Delay = TimeSpan.FromMinutes(10);
                s.Received = r => r.CorrelateById(ctx => ctx.Message.CorrelationId);
            });

        // ─── Step 1: Admission requested → assign ward ────────────────────────
        Initially(
            When(AdmissionRequested)
                .Then(ctx =>
                {
                    ctx.Saga.PatientId = ctx.Message.PatientId;
                    ctx.Saga.PatientName = ctx.Message.PatientName;
                    ctx.Saga.MedicareNumber = ctx.Message.MedicareNumber;
                    ctx.Saga.WardId = ctx.Message.WardId;
                    ctx.Saga.StartedAt = DateTime.UtcNow;
                })
                .Publish(ctx => new AssignWardCommandMessage
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PatientId = ctx.Saga.PatientId,
                    WardId = ctx.Saga.WardId
                })
                .TransitionTo(WardAssigning));
        // TransitionTo() saves state to DB before sending next command.
        // If coordinator crashes here, it restarts, reads DB, continues.

        // ─── Step 2: Ward assigned → assign doctor ────────────────────────────
        During(WardAssigning,
            When(WardAssigned)
                .Publish(ctx => new AssignDoctorCommandMessage
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PatientId = ctx.Saga.PatientId,
                    WardId = ctx.Saga.WardId
                })
                .TransitionTo(DoctorAssigning));

        // ─── Step 3: Doctor assigned → check insurance ────────────────────────
        During(DoctorAssigning,
            When(DoctorAssigned)
                .Then(ctx => ctx.Saga.DoctorId = ctx.Message.DoctorId)
                .Schedule(InsuranceCheckTimeout,
                    ctx => ctx.Init<InsuranceCheckTimeoutMessage>(new
                    {
                        CorrelationId = ctx.Saga.CorrelationId
                    }))
                .Publish(ctx => new CheckInsuranceCommandMessage
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PatientId = ctx.Saga.PatientId,
                    MedicareNumber = ctx.Saga.MedicareNumber
                })
                .TransitionTo(InsuranceChecking));

        // ─── Step 4: Insurance result ─────────────────────────────────────────
        During(InsuranceChecking,

            // Happy path: approved → create billing
            When(InsuranceApproved)
                .Unschedule(InsuranceCheckTimeout)
                .Publish(ctx => new CreateBillingRecordCommandMessage
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PatientId = ctx.Saga.PatientId,
                    AdmittedAt = ctx.Saga.StartedAt
                })
                .TransitionTo(BillingCreating),

            // Failure path: denied → compensate (undo doctor + ward)
            When(InsuranceDenied)
                .Unschedule(InsuranceCheckTimeout)
                .Then(ctx => ctx.Saga.CancellationReason = ctx.Message.Reason)
                .Publish(ctx => new UnassignDoctorCommandMessage
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PatientId = ctx.Saga.PatientId,
                    DoctorId = ctx.Saga.DoctorId!.Value
                })
                .Publish(ctx => new ReleaseWardCommandMessage
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PatientId = ctx.Saga.PatientId,
                    WardId = ctx.Saga.WardId
                })
                .TransitionTo(Compensating),

            // Timeout path: no response after 10 minutes → compensate
            When(InsuranceCheckTimeout.Received)
                .Then(ctx => ctx.Saga.CancellationReason = "Insurance check timed out after 10 minutes")
                .Publish(ctx => new UnassignDoctorCommandMessage
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PatientId = ctx.Saga.PatientId,
                    DoctorId = ctx.Saga.DoctorId!.Value
                })
                .Publish(ctx => new ReleaseWardCommandMessage
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PatientId = ctx.Saga.PatientId,
                    WardId = ctx.Saga.WardId
                })
                .TransitionTo(Compensating));

        // ─── Step 5: Billing created → saga complete ──────────────────────────
        During(BillingCreating,
            When(BillingRecordCreated)
                .Then(ctx => ctx.Saga.CompletedAt = DateTime.UtcNow)
                .TransitionTo(Completed)
                .Finalize());

        // ─── Compensating → Cancelled ─────────────────────────────────────────
        // After compensation commands sent, mark as cancelled.
        // In a real system: wait for compensation confirmations before finalising.
        During(Compensating,
            Ignore(WardAssigned),    // ignore late events during compensation
            Ignore(DoctorAssigned)); // ignore late events during compensation

        SetCompletedWhenFinalized();
    }
}
