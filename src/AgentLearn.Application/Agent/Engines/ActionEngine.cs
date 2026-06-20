using AgentLearn.Application.Agent;
using AgentLearn.Application.Tools;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace AgentLearn.Application.Agent.Engines;

public sealed class ActionEngine(
    IErpTool erpTool,
    IAuditLogger auditLogger,
    ILogger<ActionEngine> logger) : IActionEngine
{
    public async Task<ErpPostResult> ExecuteAsync(
        Guid workflowRunId,
        ReconciliationContext context,
        MatchResult matchResult,
        CancellationToken cancellationToken = default)
    {
        var remittance = context.ParsedRemittance
            ?? throw new InvalidOperationException("Remittance must be parsed before posting to ERP.");

        var request = new PaymentApplicationRequest
        {
            WorkflowRunId = workflowRunId,
            Payer = remittance.PayerName,
            PaymentReference = remittance.PaymentReference,
            TotalAmount = remittance.TotalAmount,
            Currency = remittance.Currency,
            Allocations = matchResult.Allocations,
            IdempotencyKey = workflowRunId.ToString()
        };

        var result = await erpTool.ApplyPaymentAsync(request, cancellationToken);

        if (result.Success)
        {
            await auditLogger.LogAsync(
                workflowRunId,
                "Posted to ERP",
                nameof(ActionEngine),
                StepType.ErpPost,
                new { erpDocumentId = result.ErpDocumentId, status = result.Status },
                cancellationToken);
        }
        else
        {
            logger.LogError("ERP post failed: {Error}", result.ErrorMessage);
        }

        return result;
    }
}
