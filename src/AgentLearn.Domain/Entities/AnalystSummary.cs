using AgentLearn.Domain.Enums;

namespace AgentLearn.Domain.Entities;

public sealed class AnalystSummary
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid WorkflowRunId { get; init; }
    public required string Summary { get; init; }
    public IReadOnlyList<string> EvidenceReviewed { get; init; } = [];
    public IReadOnlyList<string> InvoicesReviewed { get; init; } = [];
    public IReadOnlyList<string> CustomerHistoryReviewed { get; init; } = [];
    public required string SuggestedAction { get; init; }
    public RiskLevel RiskLevel { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
