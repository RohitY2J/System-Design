using System.Net;
using System.Net.Http.Json;
using HospitalSystem.Application.Interfaces;
using HospitalSystem.Domain.Common;
using Microsoft.Extensions.Logging;
using Polly.CircuitBreaker;

namespace HospitalSystem.Infrastructure.Http;

/// <summary>
/// HTTP client for the external insurance eligibility service.
/// Polly resilience pipeline is applied transparently via HttpClient DI registration.
///
/// Session 10: This class is completely clean — no retry logic, no circuit breaker,
/// no timeout code. Polly wraps every call automatically.
///
/// Pipeline (outermost → innermost):
///   Bulkhead(10 concurrent) → CircuitBreaker(50% failure) → Retry(3, exponential+jitter) → Timeout(5s)
///
/// Session 8 connection: similar to how MassTransit wraps messaging transparently.
/// Session 6 connection: returns Result<T> — expected failures (circuit open, timeout)
///   become Result.Failure, not exceptions.
/// </summary>
public class InsuranceServiceClient : IInsuranceServiceClient
{
    private readonly HttpClient _client;
    private readonly ILogger<InsuranceServiceClient> _logger;

    public InsuranceServiceClient(
        HttpClient client,
        ILogger<InsuranceServiceClient> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<Result<InsuranceEligibilityResult>> CheckEligibilityAsync(
        Guid patientId,
        string medicareNumber,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Polly wraps this call transparently:
            //   - Times out after 5s per attempt
            //   - Retries up to 3 times with exponential backoff + jitter
            //   - Fails fast if circuit breaker is open
            //   - Caps at 10 concurrent calls (bulkhead)
            var response = await _client.GetAsync(
                $"/api/insurance/eligibility/{patientId}?medicare={medicareNumber}",
                cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content
                    .ReadFromJsonAsync<InsuranceApiResponse>(cancellationToken: cancellationToken);

                return new InsuranceEligibilityResult(
                    IsEligible: result?.Eligible ?? false,
                    DenialReason: result?.DenialReason);
            }

            // 4xx responses — don't retry these (permanent failures)
            if (response.StatusCode == HttpStatusCode.BadRequest ||
                response.StatusCode == HttpStatusCode.NotFound)
            {
                return Error.Failure(
                    "Insurance.InvalidRequest",
                    $"Insurance service rejected the request: {response.StatusCode}");
            }

            return Error.Failure(
                "Insurance.ServiceError",
                $"Insurance service returned {(int)response.StatusCode}");
        }
        catch (BrokenCircuitException ex)
        {
            // Circuit breaker is open — service has been failing consistently
            // Fail fast instead of waiting — protects thread pool (Session 10 Scenario 3)
            _logger.LogWarning(
                "Insurance service circuit breaker is open. Failing fast. {Message}", ex.Message);

            return Error.Failure(
                "Insurance.CircuitOpen",
                "Insurance service is currently unavailable. Please try again shortly.");
        }
        catch (Polly.Timeout.TimeoutRejectedException)
        {
            // All retry attempts timed out — per-attempt timeout exceeded on every attempt
            _logger.LogWarning(
                "Insurance service timed out for patient {PatientId} after all retry attempts", patientId);

            return Error.Failure(
                "Insurance.Timeout",
                "Insurance service did not respond in time.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Internal timeout from Polly (not caller cancellation)
            return Error.Failure("Insurance.Timeout", "Insurance service request was cancelled.");
        }
    }

    // Internal DTO — maps insurance API response
    private record InsuranceApiResponse(bool Eligible, string? DenialReason);
}
