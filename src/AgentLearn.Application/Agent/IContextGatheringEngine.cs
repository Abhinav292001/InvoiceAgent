using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Agent;

public interface IContextGatheringEngine
{
    Task<ReconciliationContext> GatherAsync(
        Guid workflowRunId,
        ReconciliationRequest request,
        CancellationToken cancellationToken = default);
}
