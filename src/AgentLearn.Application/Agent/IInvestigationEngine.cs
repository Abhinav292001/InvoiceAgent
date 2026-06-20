using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Agent;

public interface IInvestigationEngine
{
    Task<InvestigationContext> InvestigateAsync(
        Guid workflowRunId,
        IncomingPayment payment,
        CancellationToken cancellationToken = default);
}

public interface IEnterpriseDecisionEngine
{
    Task<AgentDecision> DecideAsync(InvestigationContext context, CancellationToken cancellationToken = default);
}

public interface IEnterpriseActionEngine
{
    Task<ErpPostResult?> ExecuteAsync(
        Guid workflowRunId,
        InvestigationContext context,
        AgentDecision decision,
        CancellationToken cancellationToken = default);
}
