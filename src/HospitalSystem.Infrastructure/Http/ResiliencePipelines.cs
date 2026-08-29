using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

namespace HospitalSystem.Infrastructure.Http;

/// <summary>
/// Defines Polly resilience pipelines for outgoing HTTP clients.
/// Each external dependency gets its own named pipeline.
///
/// Session 10: Pipeline order matters — same concept as Session 4 Pipeline Behaviours.
///   Uses AddStandardResilienceHandler which configures:
///   RateLimiter → TotalTimeout → Retry → CircuitBreaker → AttemptTimeout
///
///   The standard handler is the Microsoft-recommended approach for .NET 8+.
///   It covers all four Session 10 scenarios out of the box.
///
/// Session 10 critical note: Polly circuit breaker is IN-PROCESS MEMORY.
///   Each app instance has its own circuit state.
///   In horizontal scaling (5 instances), circuit may be Open on Instance 1
///   but Closed on Instance 3 (fewer requests routed to it).
///   Fix: Redis shared circuit breaker state (Session 11).
/// </summary>
public static class ResiliencePipelines
{
    /// <summary>
    /// Configures the resilience pipeline for the Insurance Service HTTP client.
    ///
    /// Uses AddStandardResilienceHandler (Microsoft recommended for .NET 8+) which provides:
    ///   - Rate Limiter     → prevents overloading the service (Bulkhead equivalent)
    ///   - Total Timeout    → overall request timeout across all retries
    ///   - Retry            → retries transient failures with exponential backoff + jitter
    ///   - Circuit Breaker  → opens after threshold of failures, fails fast
    ///   - Attempt Timeout  → per-attempt timeout (innermost — applies to each retry)
    ///
    /// Addresses all three cascading failure scenarios from Session 10:
    ///   Scenario 1 (slow service)  → AttemptTimeout + RateLimiter
    ///   Scenario 2 (flapping)      → Retry + exponential backoff + jitter
    ///   Scenario 3 (dead service)  → Circuit Breaker
    /// </summary>
    public static IHttpClientBuilder AddInsuranceServiceResilience(
        this IHttpClientBuilder builder)
    {
        builder.AddStandardResilienceHandler(options =>
        {
            // ── Attempt Timeout (innermost — per retry attempt) ──────────────
            // Applied PER ATTEMPT — each retry attempt gets 5 seconds.
            // Total worst-case with 3 retries: ~18s (5s + 1s backoff + 5s + 2s backoff + 5s)
            options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(5);

            // ── Retry with exponential backoff + jitter ───────────────────────
            // Retries transient failures up to 3 times.
            // Jitter: random variation prevents synchronised retry waves (retry storm prevention).
            // Only transient errors: 500, 503, 429, network failures.
            // 400/404 are NOT retried — permanent failures won't fix themselves.
            options.Retry.MaxRetryAttempts = 3;
            options.Retry.BackoffType = Polly.DelayBackoffType.Exponential;
            options.Retry.Delay = TimeSpan.FromSeconds(1);
            options.Retry.UseJitter = true;

            // ── Circuit Breaker ───────────────────────────────────────────────
            // Opens after 50% failure rate over 30 seconds (min 10 calls).
            // When open: fails fast (no HTTP call) — protects thread pool.
            // Half-Open after 30s: probes with ONE request before closing.
            // Half-Open exists to avoid flooding a service that barely recovered.
            options.CircuitBreaker.FailureRatio = 0.5;
            options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
            options.CircuitBreaker.MinimumThroughput = 10;
            options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);

            // ── Total Timeout (outermost) ─────────────────────────────────────
            // Maximum time for entire request including all retries.
            // Prevents a request from hanging indefinitely even if individual
            // attempt timeouts keep firing.
            options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(30);
        });

        return builder;
    }
}
