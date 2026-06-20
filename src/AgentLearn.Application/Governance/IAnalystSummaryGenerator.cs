using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Governance;

public interface IAnalystSummaryGenerator
{
    AnalystSummary Generate(InvestigationContext context, AgentDecision decision);
    Task SaveAsync(AnalystSummary summary, CancellationToken cancellationToken = default);
    Task<AnalystSummary?> GetByWorkflowRunAsync(Guid workflowRunId, CancellationToken cancellationToken = default);
}
