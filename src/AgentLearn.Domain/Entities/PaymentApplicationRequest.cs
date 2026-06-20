namespace AgentLearn.Domain.Entities;

public sealed class PaymentApplicationRequest
{
    public required Guid WorkflowRunId { get; init; }
    public required string Payer { get; init; }
    public required string PaymentReference { get; init; }
    public required decimal TotalAmount { get; init; }
    public required string Currency { get; init; }
    public IReadOnlyList<MatchAllocation> Allocations { get; init; } = [];
    public required string IdempotencyKey { get; init; }
}
