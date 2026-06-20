namespace AgentLearn.Domain.Entities;

public sealed class ReconciliationRequest
{
    public string? PayerId { get; init; }
    public string? PaymentReference { get; init; }
}
