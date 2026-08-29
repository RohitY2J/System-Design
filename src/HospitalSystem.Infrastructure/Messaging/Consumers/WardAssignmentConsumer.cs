using HospitalSystem.Contracts.Messages.Saga;
using HospitalSystem.Domain.Interfaces;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HospitalSystem.Infrastructure.Messaging.Consumers;

/// <summary>
/// Handles AssignWardCommandMessage from the admission saga.
/// This is what HospitalSystem.API does when the saga tells it to assign a ward.
///
/// Session 9: This consumer is the "Step 1" service in the admission workflow.
/// It reports back to the saga via WardAssignedMessage — always passing CorrelationId.
/// Missing CorrelationId = saga stuck silently with no error.
/// </summary>
public class AssignWardCommandConsumer : IConsumer<AssignWardCommandMessage>
{
    private readonly IWardRepository _wardRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AssignWardCommandConsumer> _logger;

    public AssignWardCommandConsumer(
        IWardRepository wardRepository,
        IUnitOfWork unitOfWork,
        ILogger<AssignWardCommandConsumer> logger)
    {
        _wardRepository = wardRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<AssignWardCommandMessage> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Assigning ward {WardId} for patient {PatientId} [Saga: {CorrelationId}]",
            message.WardId, message.PatientId, message.CorrelationId);

        var ward = await _wardRepository.GetByIdAsync(message.WardId, context.CancellationToken);

        if (ward is null || !ward.HasAvailableBed)
        {
            // In a full implementation: publish WardAssignmentFailed message
            // and let saga handle compensation
            _logger.LogWarning("Ward {WardId} not available for patient {PatientId}", message.WardId, message.PatientId);
            return;
        }

        ward.OccupyBed();
        await _unitOfWork.CommitAsync(context.CancellationToken);

        // Report success back to saga — CorrelationId MUST be passed through
        await context.Publish(new WardAssignedMessage
        {
            CorrelationId = message.CorrelationId,  // ← critical — routes event to correct saga instance
            PatientId = message.PatientId,
            WardId = message.WardId
        });
    }
}

/// <summary>
/// Handles ReleaseWardCommandMessage — compensation action.
/// Called by saga when insurance is denied or times out.
/// Undoes the ward assignment made in AssignWardCommandConsumer.
/// </summary>
public class ReleaseWardCommandConsumer : IConsumer<ReleaseWardCommandMessage>
{
    private readonly IWardRepository _wardRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ReleaseWardCommandConsumer> _logger;

    public ReleaseWardCommandConsumer(
        IWardRepository wardRepository,
        IUnitOfWork unitOfWork,
        ILogger<ReleaseWardCommandConsumer> logger)
    {
        _wardRepository = wardRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ReleaseWardCommandMessage> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "COMPENSATION: Releasing ward {WardId} for patient {PatientId} [Saga: {CorrelationId}]",
            message.WardId, message.PatientId, message.CorrelationId);

        // In a real system: look up the ward assignment record and free the bed
        // For demo purposes, logging the compensation action
        await Task.CompletedTask;
    }
}
