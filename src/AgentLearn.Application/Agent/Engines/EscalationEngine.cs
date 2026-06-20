using AgentLearn.Application.Agent;
using AgentLearn.Application.Persistence;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace AgentLearn.Application.Agent.Engines;

public sealed class EscalationEngine(
    IWorkflowRunRepository repository,
    IAuditLogger auditLogger,
    ILogger<EscalationEngine> logger) : IEscalationEngine
{
    public async Task<EscalationRecord> EscalateAsync(
        Guid workflowRunId,
        ReconciliationContext context,
        MatchResult? matchResult,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var suggestedResolution = matchResult?.Decision switch
        {
            MatchDecisionType.NoMatch => "Verify payer and search email archive with alternate references.",
            MatchDecisionType.PartialMatch => "Confirm partial payment intent with customer.",
            MatchDecisionType.ReviewRequired => "Manual review of allocations against remittance advice.",
            _ => "Review workflow context and retry or post manually."
        };

        var record = new EscalationRecord
        {
            WorkflowRunId = workflowRunId,
            CreatedAt = DateTimeOffset.UtcNow,
            Reason = reason,
            SuggestedResolution = suggestedResolution
        };

        await repository.SaveEscalationAsync(record, cancellationToken);

        await auditLogger.LogAsync(
            workflowRunId,
            $"Escalated: {reason}",
            nameof(EscalationEngine),
            StepType.Escalation,
            new { reason, suggestedResolution },
            cancellationToken);

        logger.LogInformation("Workflow {WorkflowRunId} escalated: {Reason}", workflowRunId, reason);

        return record;
    }
}
