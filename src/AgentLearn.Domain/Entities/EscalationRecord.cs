namespace AgentLearn.Domain.Entities;

public sealed class EscalationRecord
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid WorkflowRunId { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required string Reason { get; init; }
    public string? SuggestedResolution { get; init; }
}
