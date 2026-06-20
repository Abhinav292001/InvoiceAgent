namespace AgentLearn.Domain.Entities;

public sealed class ToolCallAudit
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid WorkflowRunId { get; init; }
    public required string ToolName { get; init; }
    public required string Method { get; init; }
    public required string InputJson { get; init; }
    public required string OutputJson { get; init; }
    public required string Reason { get; init; }
    public long DurationMs { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}
