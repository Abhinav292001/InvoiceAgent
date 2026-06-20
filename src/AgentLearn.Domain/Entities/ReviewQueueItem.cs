using AgentLearn.Domain.Enums;

namespace AgentLearn.Domain.Entities;

public sealed class ReviewQueueItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid WorkflowRunId { get; init; }
    public required Guid PaymentId { get; init; }
    public MatchDecisionType Decision { get; init; }
    public int Confidence { get; init; }
    public ReviewQueueStatus Status { get; set; } = ReviewQueueStatus.Pending;
    public string? AssignedTo { get; set; }
    public int Priority { get; init; } = 2;
    public string? ReviewNotes { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ResolvedAt { get; set; }
}
