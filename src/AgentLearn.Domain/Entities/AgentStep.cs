using AgentLearn.Domain.Enums;

namespace AgentLearn.Domain.Entities;

public sealed class AgentStep
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid WorkflowRunId { get; init; }
    public required DateTimeOffset Timestamp { get; init; }
    public required string Action { get; init; }
    public required string Source { get; init; }
    public StepType StepType { get; init; }
    public string? DetailJson { get; init; }
}
