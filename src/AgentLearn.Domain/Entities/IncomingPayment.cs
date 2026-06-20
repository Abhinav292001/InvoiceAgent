using AgentLearn.Domain.Enums;

namespace AgentLearn.Domain.Entities;

public sealed class IncomingPayment
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string ScenarioId { get; init; }
    public required string SenderName { get; init; }
    public required decimal Amount { get; init; }
    public required string Currency { get; init; }
    public required string PaymentReference { get; init; }
    public string? PayerId { get; init; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public DateTimeOffset ReceivedAt { get; init; } = DateTimeOffset.UtcNow;
}
