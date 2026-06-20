namespace AgentLearn.Domain.Entities;

public sealed class MatchAllocation
{
    public required string InvoiceNumber { get; init; }
    public required decimal Amount { get; init; }
}
