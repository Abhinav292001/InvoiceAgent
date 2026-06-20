using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using AgentLearn.Infrastructure.Agent;

namespace AgentLearn.Application.Tests;

public sealed class AgentDecisionGuardrailsTests
{
    [Fact]
    public void Merge_WhenDecisionsMatch_CombinesEvidence()
    {
        var rule = new AgentDecision
        {
            Decision = MatchDecisionType.AutoMatch,
            Confidence = 96,
            Reason = "Rule match",
            RecommendedAction = "Post",
            Evidence = ["Remittance found"],
            Allocations = [new MatchAllocation { InvoiceNumber = "INV-1", Amount = 100m }]
        };

        var llm = new AgentDecision
        {
            Decision = MatchDecisionType.AutoMatch,
            Confidence = 94,
            Reason = "LLM confirms allocation",
            RecommendedAction = "Post to ERP",
            Evidence = ["Three invoices sum to payment"],
            Allocations = []
        };

        var merged = AgentDecisionGuardrails.Merge(rule, llm);

        Assert.Equal(MatchDecisionType.AutoMatch, merged.Decision);
        Assert.Equal(94, merged.Confidence);
        Assert.Equal(2, merged.Evidence.Count);
        Assert.Single(merged.Allocations);
    }

    [Fact]
    public void IsEscalationDecision_DetectsDuplicatePayment()
    {
        Assert.True(AgentDecisionGuardrails.IsEscalationDecision(MatchDecisionType.DuplicatePayment));
        Assert.False(AgentDecisionGuardrails.IsAutoActionDecision(MatchDecisionType.DuplicatePayment));
    }
}
