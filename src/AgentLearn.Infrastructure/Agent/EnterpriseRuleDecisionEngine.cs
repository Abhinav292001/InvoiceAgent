using AgentLearn.Application.Agent;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using AgentLearn.Infrastructure.Scenarios;

namespace AgentLearn.Infrastructure.Agent;

public sealed class EnterpriseRuleDecisionEngine : IEnterpriseDecisionEngine
{
    public Task<AgentDecision> DecideAsync(InvestigationContext context, CancellationToken cancellationToken = default)
    {
        var decision = context.ScenarioId switch
        {
            "S1" => DecideExactMatch(context),
            "S2" => DecidePartialPayment(context),
            "S3" => DecideDuplicate(context),
            "S4" => DecideLikelyMatch(context),
            "S5" => DecideNoRemittance(context),
            "S6" => DecideFxMatch(context),
            _ => DecideGeneric(context)
        };

        return Task.FromResult(decision);
    }

    private static AgentDecision DecideExactMatch(InvestigationContext ctx)
    {
        var allocations = BuildAllocationsFromRemittance(ctx);
        return new AgentDecision
        {
            Decision = MatchDecisionType.AutoMatch,
            Confidence = 96,
            Reason = "Payment amount matches remittance allocations across all referenced open invoices.",
            Evidence =
            [
                $"Remittance reference {ctx.Payment.PaymentReference}",
                $"{allocations.Count} invoices matched",
                $"Total USD {ctx.Payment.Amount:N2}"
            ],
            RecommendedAction = "Apply full payment allocation to ERP",
            Allocations = allocations
        };
    }

    private static AgentDecision DecidePartialPayment(InvestigationContext ctx)
    {
        var amount = ctx.Payment.Amount;
        var invoice = ctx.OpenInvoices.FirstOrDefault();
        var allocations = invoice is not null
            ? new List<MatchAllocation> { new() { InvoiceNumber = invoice.InvoiceNumber, Amount = amount } }
            : [];

        return new AgentDecision
        {
            Decision = MatchDecisionType.PartialPayment,
            Confidence = 87,
            Reason = "Customer dispute detected — shipping charges deducted from invoice total.",
            Evidence =
            [
                "Email dated 2026-06-15",
                "Shipping charge dispute",
                ctx.DisputeEmail?.Subject ?? "Dispute email found"
            ],
            RecommendedAction = "Apply partial payment; leave USD 2,000 open on invoice",
            Allocations = allocations
        };
    }

    private static AgentDecision DecideDuplicate(InvestigationContext ctx)
    {
        var closed = ctx.InvoiceHistory.FirstOrDefault(i => i.Status == InvoiceStatus.Closed);
        return new AgentDecision
        {
            Decision = MatchDecisionType.DuplicatePayment,
            Confidence = 92,
            Reason = "Invoice already closed — payment appears to be a duplicate.",
            Evidence =
            [
                $"Invoice {closed?.InvoiceNumber ?? "INV-2001"} status: Closed",
                "ERP duplicate payment check returned true",
                $"Payment reference {ctx.Payment.PaymentReference}"
            ],
            RecommendedAction = "Escalate for manual review — do not post",
            Allocations = []
        };
    }

    private static AgentDecision DecideLikelyMatch(InvestigationContext ctx)
    {
        var inv = ctx.OpenInvoices.FirstOrDefault();
        var allocations = inv is not null
            ? new List<MatchAllocation> { new() { InvoiceNumber = inv.InvoiceNumber, Amount = ctx.Payment.Amount } }
            : [];

        return new AgentDecision
        {
            Decision = MatchDecisionType.LikelyMatch,
            Confidence = 75,
            Reason = "Sender name differs from invoice customer but corporate hierarchy links ACME HOLDINGS to Acme Corp.",
            Evidence =
            [
                $"Payment sender: {ctx.Payment.SenderName}",
                $"Invoice customer: {ctx.Customer?.LegalName}",
                $"Hierarchy: {ctx.Hierarchy?.ParentCompany} -> {string.Join(", ", ctx.Hierarchy?.Subsidiaries ?? [])}"
            ],
            RecommendedAction = "Escalate for analyst confirmation before posting",
            Allocations = allocations
        };
    }

    private static AgentDecision DecideNoRemittance(InvestigationContext ctx)
    {
        return new AgentDecision
        {
            Decision = MatchDecisionType.Escalate,
            Confidence = 45,
            Reason = "No remittance advice found. Open invoices and payment history insufficient for auto-match.",
            Evidence =
            [
                "No remittance email located",
                $"{ctx.OpenInvoices.Count} open invoices reviewed",
                ctx.PaymentBehavior?.Notes.FirstOrDefault() ?? "Payment behavior reviewed"
            ],
            RecommendedAction = "Assign to analyst for manual matching",
            Allocations = []
        };
    }

    private static AgentDecision DecideFxMatch(InvestigationContext ctx)
    {
        var inv = ctx.OpenInvoices.FirstOrDefault();
        var allocations = inv is not null
            ? new List<MatchAllocation> { new() { InvoiceNumber = inv.InvoiceNumber, Amount = inv.OpenBalance } }
            : [];

        return new AgentDecision
        {
            Decision = MatchDecisionType.FxMatch,
            Confidence = 82,
            Reason = $"Cross-currency payment. EUR {ctx.Payment.Amount:N2} at FX rate {ctx.FxRate:F2} approximates USD invoice balance.",
            Evidence =
            [
                $"Payment currency: {ctx.Payment.Currency}",
                "Invoice currency: USD",
                $"FX rate: {ctx.FxRate:F2}",
                ctx.RemittanceEmail?.Subject ?? "Remittance found"
            ],
            RecommendedAction = "Escalate for FX review before posting",
            Allocations = allocations
        };
    }

    private static AgentDecision DecideGeneric(InvestigationContext ctx) => new()
    {
        Decision = MatchDecisionType.ReviewRequired,
        Confidence = 50,
        Reason = "Unable to determine match automatically.",
        Evidence = [],
        RecommendedAction = "Manual review required",
        Allocations = []
    };

    private static List<MatchAllocation> BuildAllocationsFromRemittance(InvestigationContext ctx)
    {
        if (ctx.ParsedRemittance is null)
            return [];

        return ctx.ParsedRemittance.LineItems
            .Where(l => !string.IsNullOrWhiteSpace(l.InvoiceNumber))
            .Select(l => new MatchAllocation { InvoiceNumber = l.InvoiceNumber!, Amount = l.Amount })
            .ToList();
    }
}
