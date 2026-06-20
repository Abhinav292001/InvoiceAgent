namespace AgentLearn.Domain.Entities;

public sealed class ReconciliationContext
{
    public required Guid WorkflowRunId { get; init; }
    public IReadOnlyList<Invoice> OpenInvoices { get; init; } = [];
    public EmailSearchResult? RemittanceEmail { get; init; }
    public CustomerProfile? Customer { get; init; }
    public RemittanceAdvice? ParsedRemittance { get; set; }
}
