using AgentLearn.Domain.Enums;

namespace AgentLearn.Domain.Entities;

public sealed class MatchResult
{
    public required MatchDecisionType Decision { get; init; }
    public required int Confidence { get; init; }
    public IReadOnlyList<MatchAllocation> Allocations { get; init; } = [];
    public required string Rationale { get; init; }
    public int LlmConfidence { get; init; }
    public int RuleScore { get; init; }
}
