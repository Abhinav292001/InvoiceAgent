using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Tools;

public interface IInvoiceTool
{
    Task<IReadOnlyList<Invoice>> GetOpenInvoicesAsync(string? payerHint, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Invoice>> GetInvoiceHistoryAsync(string payerId, CancellationToken cancellationToken = default);
    Task<Invoice?> GetInvoiceByNumberAsync(string invoiceNumber, CancellationToken cancellationToken = default);
    Task<InvoiceStatusInfo?> GetInvoiceStatusAsync(string invoiceNumber, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Invoice>> GetDisputedInvoicesAsync(string payerId, CancellationToken cancellationToken = default);
}

public sealed record InvoiceStatusInfo(string InvoiceNumber, Domain.Enums.InvoiceStatus Status);
