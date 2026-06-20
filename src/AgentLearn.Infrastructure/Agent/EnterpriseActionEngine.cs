using AgentLearn.Application.Agent;
using AgentLearn.Application.Tools;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;

namespace AgentLearn.Infrastructure.Agent;

public sealed class EnterpriseActionEngine(IErpTool erpTool) : IEnterpriseActionEngine
{
    public async Task<ErpPostResult?> ExecuteAsync(
        Guid workflowRunId,
        InvestigationContext context,
        AgentDecision decision,
        CancellationToken cancellationToken = default)
    {
        if (decision.Decision is not (MatchDecisionType.AutoMatch or MatchDecisionType.PartialPayment))
            return null;

        var request = new PaymentApplicationRequest
        {
            WorkflowRunId = workflowRunId,
            Payer = context.Customer?.LegalName ?? context.Payment.SenderName,
            PaymentReference = context.Payment.PaymentReference,
            TotalAmount = context.Payment.Amount,
            Currency = context.Payment.Currency,
            Allocations = decision.Allocations,
            IdempotencyKey = workflowRunId.ToString()
        };

        return await erpTool.ApplyPaymentAsync(request, cancellationToken);
    }
}
