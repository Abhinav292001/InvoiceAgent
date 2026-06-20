using AgentLearn.Application.Agent;
using AgentLearn.Application.Options;
using AgentLearn.Application.Persistence;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AgentLearn.Application.Workflows;

public sealed class ReconciliationWorkflow(
    IWorkflowRunRepository repository,
    IContextGatheringEngine contextGatheringEngine,
    IDecisionEngine decisionEngine,
    IActionEngine actionEngine,
    IEscalationEngine escalationEngine,
    IAuditLogger auditLogger,
    IOptions<AgentOptions> options,
    ILogger<ReconciliationWorkflow> logger) : IReconciliationWorkflow
{
    public async Task<WorkflowRun> RunAsync(ReconciliationRequest request, CancellationToken cancellationToken = default)
    {
        var run = new WorkflowRun
        {
            StartedAt = DateTimeOffset.UtcNow,
            PayerId = request.PayerId,
            PaymentReference = request.PaymentReference
        };

        await repository.CreateAsync(run, cancellationToken);

        try
        {
            var context = await contextGatheringEngine.GatherAsync(run.Id, request, cancellationToken);

            if (context.RemittanceEmail is null)
            {
                await escalationEngine.EscalateAsync(
                    run.Id, context, null, "Remittance advice not found", cancellationToken);
                run.Status = WorkflowRunStatus.Escalated;
                run.EscalationReason = "Remittance advice not found";
                run.CompletedAt = DateTimeOffset.UtcNow;
                await repository.UpdateAsync(run, cancellationToken);
                return run;
            }

            var matchResult = await decisionEngine.DecideAsync(context, cancellationToken);
            if (context.ParsedRemittance is null)
                throw new InvalidOperationException("Decision engine must parse remittance.");

            run.Decision = matchResult.Decision;
            run.Confidence = matchResult.Confidence;

            await auditLogger.LogAsync(
                run.Id,
                $"Decision: {ToDisplayDecision(matchResult.Decision)}, Confidence: {matchResult.Confidence}%",
                nameof(ReconciliationWorkflow),
                StepType.Decision,
                new
                {
                    decision = matchResult.Decision.ToString(),
                    confidence = matchResult.Confidence,
                    rationale = matchResult.Rationale
                },
                cancellationToken);

            var threshold = options.Value.AutoPostConfidenceThreshold;
            var canAutoPost = matchResult.Confidence >= threshold
                && matchResult.Decision is MatchDecisionType.SingleInvoiceMatch or MatchDecisionType.MultiInvoiceMatch;

            if (canAutoPost)
            {
                var erpResult = await actionEngine.ExecuteAsync(run.Id, context, matchResult, cancellationToken);

                if (erpResult.Success)
                {
                    run.Status = WorkflowRunStatus.Posted;
                    run.ErpDocumentId = erpResult.ErpDocumentId;
                }
                else
                {
                    await escalationEngine.EscalateAsync(
                        run.Id, context, matchResult, $"ERP post failed: {erpResult.ErrorMessage}", cancellationToken);
                    run.Status = WorkflowRunStatus.Escalated;
                    run.EscalationReason = erpResult.ErrorMessage;
                }
            }
            else
            {
                var reason = matchResult.Decision == MatchDecisionType.ReviewRequired
                    ? "Rule validation failed"
                    : $"Confidence {matchResult.Confidence}% below threshold {threshold}%";

                await escalationEngine.EscalateAsync(run.Id, context, matchResult, reason, cancellationToken);
                run.Status = WorkflowRunStatus.Escalated;
                run.EscalationReason = reason;
            }

            run.CompletedAt = DateTimeOffset.UtcNow;
            await repository.UpdateAsync(run, cancellationToken);
            return run;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Reconciliation workflow failed for run {RunId}", run.Id);
            run.Status = WorkflowRunStatus.Failed;
            run.EscalationReason = ex.Message;
            run.CompletedAt = DateTimeOffset.UtcNow;
            await repository.UpdateAsync(run, cancellationToken);

            await auditLogger.LogAsync(
                run.Id,
                $"Failed: {ex.Message}",
                nameof(ReconciliationWorkflow),
                StepType.System,
                cancellationToken: cancellationToken);

            throw;
        }
    }

    private static string ToDisplayDecision(MatchDecisionType decision) => decision switch
    {
        MatchDecisionType.SingleInvoiceMatch => "SINGLE_INVOICE_MATCH",
        MatchDecisionType.MultiInvoiceMatch => "MULTI_INVOICE_MATCH",
        MatchDecisionType.PartialMatch => "PARTIAL_MATCH",
        MatchDecisionType.NoMatch => "NO_MATCH",
        MatchDecisionType.ReviewRequired => "REVIEW_REQUIRED",
        _ => decision.ToString()
    };
}
