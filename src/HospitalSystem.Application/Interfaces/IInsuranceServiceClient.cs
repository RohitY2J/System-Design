using HospitalSystem.Domain.Common;

namespace HospitalSystem.Application.Interfaces;

/// <summary>
/// Contract for checking patient insurance eligibility.
/// Lives in Application — Application defines WHAT it needs.
/// Infrastructure (InsuranceServiceClient) defines HOW to deliver it.
///
/// Session 10: This interface is the seam where Polly resilience is applied.
/// The Application layer calls this. It has no idea Polly, retries, or
/// circuit breakers exist — that's Infrastructure's concern.
///
/// Session 1 connection: same Dependency Inversion principle as IPatientRepository.
/// </summary>
public interface IInsuranceServiceClient
{
    /// <summary>
    /// Checks whether a patient's Medicare number is eligible for coverage.
    /// Returns Result.Failure if the service is unavailable — never throws for
    /// expected failures (Session 6 — Result Pattern).
    /// </summary>
    Task<Result<InsuranceEligibilityResult>> CheckEligibilityAsync(
        Guid patientId,
        string medicareNumber,
        CancellationToken cancellationToken = default);
}

/// <summary>Response from the insurance eligibility check.</summary>
public record InsuranceEligibilityResult(
    bool IsEligible,
    string? DenialReason = null);
