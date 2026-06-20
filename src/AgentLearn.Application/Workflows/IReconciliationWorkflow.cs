using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Workflows;

public interface IReconciliationWorkflow
{
    Task<WorkflowRun> RunAsync(ReconciliationRequest request, CancellationToken cancellationToken = default);
}
