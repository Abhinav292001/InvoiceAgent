using AgentLearn.Application.Agent;
using AgentLearn.Application.Options;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AgentLearn.Infrastructure.Agent;

public sealed class RuleBasedDecisionEngine(
    IOptions<AgentOptions> options,
    ILogger<RuleBasedDecisionEngine> logger) : IDecisionEngine
{
    public Task<MatchResult> DecideAsync(ReconciliationContext context, CancellationToken cancellationToken = default)
    {
        if (context.RemittanceEmail is null)
        {
            return Task.FromResult(new MatchResult
            {
                Decision = MatchDecisionType.NoMatch,
                Confidence = 0,
                Rationale = "No remittance email available for matching.",
                LlmConfidence = 0,
                RuleScore = 0
            });
        }

        var rawText = context.RemittanceEmail.Body +
                      (context.RemittanceEmail.AttachmentText ?? string.Empty);

        var remittance = RemittanceParser.Parse(rawText);
        context.ParsedRemittance = remittance;

        var allocations = remittance.LineItems
            .Where(l => !string.IsNullOrWhiteSpace(l.InvoiceNumber))
            .Select(l => new MatchAllocation
            {
                InvoiceNumber = l.InvoiceNumber!,
                Amount = l.Amount
            })
            .ToList();

        var agentOptions = options.Value;
        var ruleScore = DecisionRuleValidator.ComputeRuleScore(context, remittance, allocations, agentOptions);
        var decision = DecisionRuleValidator.ClassifyDecision(allocations, context, remittance, ruleScore, agentOptions);

        // Simulated LLM confidence for demo — high when rules pass
        var llmConfidence = decision switch
        {
            MatchDecisionType.MultiInvoiceMatch => 91,
            MatchDecisionType.SingleInvoiceMatch => 93,
            MatchDecisionType.PartialMatch => 72,
            MatchDecisionType.ReviewRequired => 55,
            _ => 20
        };

        var finalConfidence = Math.Min(llmConfidence, ruleScore);

        logger.LogInformation(
            "Rule-based decision: {Decision} at {Confidence}% (LLM={Llm}, Rules={Rules})",
            decision, finalConfidence, llmConfidence, ruleScore);

        var rationale = decision == MatchDecisionType.MultiInvoiceMatch
            ? $"Payment reference {remittance.PaymentReference} lists {string.Join(" and ", allocations.Select(a => a.InvoiceNumber))}; amounts sum to remittance total."
            : $"Matched {allocations.Count} invoice(s) from remittance advice with rule score {ruleScore}.";

        return Task.FromResult(new MatchResult
        {
            Decision = decision,
            Confidence = finalConfidence,
            Allocations = allocations,
            Rationale = rationale,
            LlmConfidence = llmConfidence,
            RuleScore = ruleScore
        });
    }
}
