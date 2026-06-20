using AgentLearn.Domain.Enums;

namespace AgentLearn.Domain.Entities;

public sealed class WorkflowRun
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; set; }
    public WorkflowRunStatus Status { get; set; } = WorkflowRunStatus.Running;
    public MatchDecisionType? Decision { get; set; }
    public int? Confidence { get; set; }
    public string? ErpDocumentId { get; set; }
    public string? EscalationReason { get; set; }
    public string? PayerId { get; init; }
    public string? PaymentReference { get; init; }
    public Guid? PaymentId { get; set; }
    public string? ScenarioId { get; set; }
    public string? DecisionJson { get; set; }
}
