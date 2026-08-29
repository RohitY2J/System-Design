using HospitalSystem.Contracts.Messages;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HospitalSystem.Infrastructure.Messaging;

/// <summary>
/// Example consumer for PatientAdmittedMessage.
/// In a real microservices system, this would live in a separate service (NotificationService).
/// Included here to demonstrate the consumer pattern.
/// 
/// Design rules:
/// - Message carries everything needed — no database queries
/// - If this throws, MassTransit retries automatically
/// - After MaxRetries, message moves to RabbitMQ Dead Letter Queue
/// - This consumer MUST be idempotent (Session 12)
/// </summary>
public class PatientAdmittedConsumer : IConsumer<PatientAdmittedMessage>
{
    private readonly ILogger<PatientAdmittedConsumer> _logger;

    public PatientAdmittedConsumer(ILogger<PatientAdmittedConsumer> logger)
    {
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PatientAdmittedMessage> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Patient admitted: {PatientId} — {PatientName} admitted to ward {WardId} at {AdmittedAt}",
            message.PatientId,
            message.PatientName,
            message.WardId,
            message.AdmittedAt);

        // In production: call SMS service, email service, notification service
        // using message.MobileNumber and message.Email — no DB query needed
        // Example:
        // await _smsService.SendAsync(message.MobileNumber, $"Welcome, {message.PatientName}");
        // await _emailService.SendAsync(message.Email, "Admission confirmation", ...);

        await Task.CompletedTask;
    }
}
