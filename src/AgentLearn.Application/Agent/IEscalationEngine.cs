using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Agent;

public interface IEscalationEngine
{
    Task<EscalationRecord> EscalateAsync(
        Guid workflowRunId,
        ReconciliationContext context,
        MatchResult? matchResult,
        string reason,
        CancellationToken cancellationToken = default);
}
