using AgentLearn.Application.Governance;
using AgentLearn.Application.Tools;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;

namespace AgentLearn.Infrastructure.Tools;

public sealed class EscalationToolImpl(
    IErpTool erpTool,
    IReviewQueueService reviewQueue) : IEscalationTool
{
    public async Task<ReviewQueueItem> CreateReviewItemAsync(
        Guid workflowRunId,
        Guid paymentId,
        AgentDecision decision,
        CancellationToken cancellationToken = default)
    {
        var priority = decision.Decision switch
        {
            MatchDecisionType.DuplicatePayment => 1,
            MatchDecisionType.Escalate => 2,
            _ => 2
        };

        var item = new ReviewQueueItem
        {
            WorkflowRunId = workflowRunId,
            PaymentId = paymentId,
            Decision = decision.Decision,
            Confidence = decision.Confidence,
            Status = ReviewQueueStatus.Pending,
            Priority = priority
        };

        await reviewQueue.EnqueueAsync(item, cancellationToken);
        return item;
    }

    public Task<string> CreateErpEscalationAsync(
        Guid workflowRunId,
        AgentDecision decision,
        CancellationToken cancellationToken = default) =>
        erpTool.CreateEscalationTaskAsync(decision.RecommendedAction, workflowRunId, cancellationToken);
}
