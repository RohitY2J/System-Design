using HospitalSystem.Contracts.Messages.Saga;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HospitalSystem.Infrastructure.Messaging.Consumers;

/// <summary>
/// Simulates InsuranceService handling CheckInsuranceCommandMessage.
/// In production this would be a separate InsuranceService application.
/// Included here to demonstrate the saga step and CorrelationId pattern.
///
/// Session 9: Always copy CorrelationId from incoming command to outgoing event.
/// This is how MassTransit routes the event back to the correct saga instance.
/// </summary>
public class CheckInsuranceCommandConsumer : IConsumer<CheckInsuranceCommandMessage>
{
    private readonly ILogger<CheckInsuranceCommandConsumer> _logger;

    public CheckInsuranceCommandConsumer(ILogger<CheckInsuranceCommandConsumer> logger)
    {
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CheckInsuranceCommandMessage> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Checking insurance for patient {PatientId} Medicare: {Medicare} [Saga: {CorrelationId}]",
            message.PatientId, message.MedicareNumber, message.CorrelationId);

        // Simulate insurance check (in production: call external insurance API with Polly resilience)
        await Task.Delay(500, context.CancellationToken);

        // Approve all Medicare numbers starting with "1" for demo purposes
        var approved = message.MedicareNumber.StartsWith("1");

        if (approved)
        {
            await context.Publish(new InsuranceApprovedMessage
            {
                CorrelationId = message.CorrelationId,  // ← MUST pass through
                PatientId = message.PatientId
            });
        }
        else
        {
            await context.Publish(new InsuranceDeniedMessage
            {
                CorrelationId = message.CorrelationId,  // ← MUST pass through
                PatientId = message.PatientId,
                Reason = $"Medicare number {message.MedicareNumber} not eligible"
            });
        }
    }
}
