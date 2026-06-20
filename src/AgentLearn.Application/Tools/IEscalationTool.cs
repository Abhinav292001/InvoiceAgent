using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Tools;

public interface IEscalationTool
{
    Task<ReviewQueueItem> CreateReviewItemAsync(
        Guid workflowRunId,
        Guid paymentId,
        AgentDecision decision,
        CancellationToken cancellationToken = default);

    Task<string> CreateErpEscalationAsync(
        Guid workflowRunId,
        AgentDecision decision,
        CancellationToken cancellationToken = default);
}
