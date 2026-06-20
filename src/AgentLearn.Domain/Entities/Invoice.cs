namespace AgentLearn.Domain.Entities;

public sealed class Invoice
{
    public required string InvoiceNumber { get; init; }
    public required string PayerId { get; init; }
    public required string PayerName { get; init; }
    public required decimal OpenBalance { get; init; }
    public required string Currency { get; init; }
    public DateOnly DueDate { get; init; }
    public Enums.InvoiceStatus Status { get; init; } = Enums.InvoiceStatus.Open;
}
