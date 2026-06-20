using AgentLearn.Domain.Enums;

namespace AgentLearn.Domain.Entities;

public sealed class AgentDecision
{
    public required MatchDecisionType Decision { get; init; }
    public required int Confidence { get; init; }
    public required string Reason { get; init; }
    public IReadOnlyList<string> Evidence { get; init; } = [];
    public required string RecommendedAction { get; init; }
    public IReadOnlyList<MatchAllocation> Allocations { get; init; } = [];
}
