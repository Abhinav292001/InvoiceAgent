namespace AgentLearn.Domain.Entities;

public sealed class CustomerProfile
{
    public required string PayerId { get; init; }
    public required string LegalName { get; init; }
    public IReadOnlyList<string> Aliases { get; init; } = [];
    public string? AccountNumber { get; init; }
}
