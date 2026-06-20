using System.Text.Json;
using AgentLearn.Application.Governance;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using AgentLearn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgentLearn.Infrastructure.Governance;

public sealed class AnalystSummaryGenerator(AgentLearnDbContext db) : IAnalystSummaryGenerator
{
    public AnalystSummary Generate(InvestigationContext context, AgentDecision decision)
    {
        var evidence = decision.Evidence.ToList();
        if (context.RemittanceEmail is not null)
            evidence.Add($"Remittance: {context.RemittanceEmail.Subject}");
        if (context.DisputeEmail is not null)
            evidence.Add($"Dispute email: {context.DisputeEmail.Subject}");

        var invoices = context.OpenInvoices
            .Select(i => $"{i.InvoiceNumber}: {i.Currency} {i.OpenBalance:N2} ({i.Status})")
            .ToList();

        var customerHistory = new List<string>();
        if (context.Customer is not null)
            customerHistory.Add($"Customer: {context.Customer.LegalName}");
        if (context.Hierarchy is not null)
            customerHistory.Add($"Hierarchy: {context.Hierarchy.ParentCompany} -> {string.Join(", ", context.Hierarchy.Subsidiaries)}");
        if (context.PaymentBehavior is not null)
            customerHistory.Add($"Avg days to pay: {context.PaymentBehavior.AverageDaysToPay}");

        var risk = decision.Decision switch
        {
            MatchDecisionType.AutoMatch or MatchDecisionType.PartialPayment => RiskLevel.Low,
            MatchDecisionType.LikelyMatch or MatchDecisionType.FxMatch => RiskLevel.Medium,
            _ => RiskLevel.High
        };

        if (decision.Confidence < 80)
            risk = RiskLevel.High;

        var summary = decision.Decision switch
        {
            MatchDecisionType.DuplicatePayment =>
                $"Payment {context.Payment.PaymentReference} appears to duplicate a prior settlement against closed invoice(s). Manual review required before any ERP action.",
            MatchDecisionType.LikelyMatch =>
                $"Payment from {context.Payment.SenderName} likely belongs to {context.Customer?.LegalName} based on corporate hierarchy. Confidence {decision.Confidence}%.",
            MatchDecisionType.Escalate =>
                $"Payment {context.Payment.Amount:N2} {context.Payment.Currency} received without remittance advice. Investigation of open invoices and payment history inconclusive for auto-match.",
            MatchDecisionType.FxMatch =>
                $"Cross-currency payment detected ({context.Payment.Currency} vs invoice USD). FX conversion appears plausible at rate {context.FxRate:P0} but requires analyst confirmation.",
            MatchDecisionType.PartialPayment =>
                $"Partial payment with customer dispute. {decision.Reason}",
            _ =>
                $"Payment investigation complete. {decision.Reason}"
        };

        return new AnalystSummary
        {
            WorkflowRunId = context.WorkflowRunId,
            Summary = summary,
            EvidenceReviewed = evidence,
            InvoicesReviewed = invoices,
            CustomerHistoryReviewed = customerHistory,
            SuggestedAction = decision.RecommendedAction,
            RiskLevel = risk
        };
    }

    public async Task SaveAsync(AnalystSummary summary, CancellationToken cancellationToken = default)
    {
        db.AnalystSummaries.Add(new AnalystSummaryEntity
        {
            Id = summary.Id,
            WorkflowRunId = summary.WorkflowRunId,
            Summary = summary.Summary,
            EvidenceJson = JsonSerializer.Serialize(summary.EvidenceReviewed),
            InvoicesJson = JsonSerializer.Serialize(summary.InvoicesReviewed),
            CustomerHistoryJson = JsonSerializer.Serialize(summary.CustomerHistoryReviewed),
            SuggestedAction = summary.SuggestedAction,
            RiskLevel = summary.RiskLevel,
            CreatedAt = summary.CreatedAt
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<AnalystSummary?> GetByWorkflowRunAsync(Guid workflowRunId, CancellationToken cancellationToken = default)
    {
        var e = await db.AnalystSummaries.AsNoTracking()
            .FirstOrDefaultAsync(s => s.WorkflowRunId == workflowRunId, cancellationToken);
        if (e is null) return null;

        return new AnalystSummary
        {
            Id = e.Id,
            WorkflowRunId = e.WorkflowRunId,
            Summary = e.Summary,
            EvidenceReviewed = JsonSerializer.Deserialize<List<string>>(e.EvidenceJson) ?? [],
            InvoicesReviewed = JsonSerializer.Deserialize<List<string>>(e.InvoicesJson) ?? [],
            CustomerHistoryReviewed = JsonSerializer.Deserialize<List<string>>(e.CustomerHistoryJson) ?? [],
            SuggestedAction = e.SuggestedAction,
            RiskLevel = e.RiskLevel,
            CreatedAt = e.CreatedAt
        };
    }
}
