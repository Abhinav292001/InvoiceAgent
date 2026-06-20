using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Workflows;

public interface IPaymentInvestigationWorkflow
{
    Task<WorkflowRun> RunAsync(Guid paymentId, Guid? existingRunId = null, CancellationToken cancellationToken = default);
}

public interface IWorkflowExecutor
{
    Task<Guid> StartInvestigationAsync(Guid paymentId, CancellationToken cancellationToken = default);
}
