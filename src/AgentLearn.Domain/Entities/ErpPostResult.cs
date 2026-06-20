namespace AgentLearn.Domain.Entities;

public sealed class ErpPostResult
{
    public required bool Success { get; init; }
    public string? ErpDocumentId { get; init; }
    public string? Status { get; init; }
    public string? ErrorMessage { get; init; }
}
