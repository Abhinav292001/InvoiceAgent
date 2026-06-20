using AgentLearn.Application.Options;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using System.Text.RegularExpressions;

namespace AgentLearn.Infrastructure.Agent;

public static class RemittanceParser
{
    private static readonly Regex PaymentRefRegex = new(@"Payment Reference:\s*(\S+)", RegexOptions.IgnoreCase);
    private static readonly Regex TotalAmountRegex = new(@"Total Amount:\s*([A-Z]{3})\s*([\d,]+\.?\d*)", RegexOptions.IgnoreCase);
    private static readonly Regex LineItemRegex = new(@"-\s*(INV-\d+):\s*([A-Z]{3})\s*([\d,]+\.?\d*)", RegexOptions.IgnoreCase);

    public static RemittanceAdvice Parse(string rawText)
    {
        var paymentRef = PaymentRefRegex.Match(rawText).Groups[1].Value;
        var totalMatch = TotalAmountRegex.Match(rawText);
        if (!totalMatch.Success)
            throw new FormatException("Could not parse remittance total amount.");

        var currency = totalMatch.Groups[1].Value.ToUpperInvariant();
        var total = decimal.Parse(totalMatch.Groups[2].Value.Replace(",", ""));

        var lineItems = LineItemRegex.Matches(rawText)
            .Select(m => new RemittanceLineItem
            {
                InvoiceNumber = m.Groups[1].Value,
                Amount = decimal.Parse(m.Groups[3].Value.Replace(",", ""))
            })
            .ToList();

        var payerLine = rawText.Split('\n')
            .FirstOrDefault(l => l.Contains("Payer:", StringComparison.OrdinalIgnoreCase));
        var payerName = payerLine?.Split(':').LastOrDefault()?.Trim() ?? "Unknown";

        return new RemittanceAdvice
        {
            PayerName = payerName,
            PaymentReference = paymentRef,
            TotalAmount = total,
            Currency = currency,
            LineItems = lineItems
        };
    }
}

public static class DecisionRuleValidator
{
    public static int ComputeRuleScore(
        ReconciliationContext context,
        RemittanceAdvice remittance,
        IReadOnlyList<MatchAllocation> allocations,
        AgentOptions options)
    {
        var score = 100;

        var allocationTotal = allocations.Sum(a => a.Amount);
        if (Math.Abs(allocationTotal - remittance.TotalAmount) > options.AmountTolerance)
            score -= 50;

        var openByNumber = context.OpenInvoices.ToDictionary(i => i.InvoiceNumber, StringComparer.OrdinalIgnoreCase);

        foreach (var allocation in allocations)
        {
            if (!openByNumber.TryGetValue(allocation.InvoiceNumber, out var invoice))
            {
                score -= 30;
                continue;
            }

            if (allocation.Amount > invoice.OpenBalance + options.AmountTolerance)
                score -= 25;
        }

        if (context.Customer is not null &&
            !remittance.PayerName.Contains(context.Customer.LegalName, StringComparison.OrdinalIgnoreCase) &&
            !context.Customer.Aliases.Any(a => remittance.PayerName.Contains(a, StringComparison.OrdinalIgnoreCase)))
        {
            score -= 15;
        }

        return Math.Max(0, score);
    }

    public static MatchDecisionType ClassifyDecision(
        IReadOnlyList<MatchAllocation> allocations,
        ReconciliationContext context,
        RemittanceAdvice remittance,
        int ruleScore,
        AgentOptions options)
    {
        if (ruleScore < 70)
            return MatchDecisionType.ReviewRequired;

        if (allocations.Count == 0)
            return MatchDecisionType.NoMatch;

        var allocationTotal = allocations.Sum(a => a.Amount);
        if (allocationTotal < remittance.TotalAmount - options.AmountTolerance)
            return MatchDecisionType.PartialMatch;

        return allocations.Count switch
        {
            1 => MatchDecisionType.SingleInvoiceMatch,
            > 1 => MatchDecisionType.MultiInvoiceMatch,
            _ => MatchDecisionType.NoMatch
        };
    }
}
