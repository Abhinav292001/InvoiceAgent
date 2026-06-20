using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Agent;

public interface IActionEngine
{
    Task<ErpPostResult> ExecuteAsync(
        Guid workflowRunId,
        ReconciliationContext context,
        MatchResult matchResult,
        CancellationToken cancellationToken = default);
}
