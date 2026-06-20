using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;

namespace AgentLearn.Infrastructure.Agent;

public static class AgentDecisionGuardrails
{
    public static AgentDecision Merge(AgentDecision rule, AgentDecision llm)
    {
        if (rule.Decision != llm.Decision)
            return rule;

        var evidence = rule.Evidence
            .Concat(llm.Evidence)
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var reason = string.IsNullOrWhiteSpace(llm.Reason)
            ? rule.Reason
            : llm.Reason.Contains(rule.Reason, StringComparison.OrdinalIgnoreCase)
                ? llm.Reason
                : $"{rule.Reason} Gemini analysis: {llm.Reason}";

        return new AgentDecision
        {
            Decision = rule.Decision,
            Confidence = Math.Min(rule.Confidence, llm.Confidence),
            Reason = reason,
            Evidence = evidence,
            RecommendedAction = string.IsNullOrWhiteSpace(llm.RecommendedAction)
                ? rule.RecommendedAction
                : rule.RecommendedAction,
            Allocations = rule.Allocations.Count > 0 ? rule.Allocations : llm.Allocations
        };
    }

    public static bool IsEscalationDecision(MatchDecisionType decision) =>
        decision is MatchDecisionType.DuplicatePayment
            or MatchDecisionType.LikelyMatch
            or MatchDecisionType.Escalate
            or MatchDecisionType.FxMatch
            or MatchDecisionType.ReviewRequired;

    public static bool IsAutoActionDecision(MatchDecisionType decision) =>
        decision is MatchDecisionType.AutoMatch or MatchDecisionType.PartialPayment;
}
