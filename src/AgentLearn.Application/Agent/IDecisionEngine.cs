using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Agent;

public interface IDecisionEngine
{
    Task<MatchResult> DecideAsync(ReconciliationContext context, CancellationToken cancellationToken = default);
}
