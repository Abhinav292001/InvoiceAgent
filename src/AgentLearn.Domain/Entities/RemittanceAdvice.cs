namespace AgentLearn.Domain.Entities;

public sealed class RemittanceAdvice
{
    public required string PayerName { get; init; }
    public required string PaymentReference { get; init; }
    public required decimal TotalAmount { get; init; }
    public required string Currency { get; init; }
    public IReadOnlyList<RemittanceLineItem> LineItems { get; init; } = [];
}

public sealed class RemittanceLineItem
{
    public string? InvoiceNumber { get; init; }
    public required decimal Amount { get; init; }
}
