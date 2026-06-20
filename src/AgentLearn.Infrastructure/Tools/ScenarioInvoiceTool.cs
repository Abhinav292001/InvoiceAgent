using AgentLearn.Application.Governance;
using AgentLearn.Application.Tools;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using AgentLearn.Infrastructure.Scenarios;
using AgentLearn.Infrastructure.Governance;

namespace AgentLearn.Infrastructure.Tools;

public sealed class ScenarioInvoiceTool(
    IScenarioContext scenarioContext,
    IToolAuditLogger auditLogger,
    IWorkflowExecutionContext workflowContext) : IInvoiceTool
{
    public Task<IReadOnlyList<Invoice>> GetOpenInvoicesAsync(string? payerHint, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "InvoiceTool", nameof(GetOpenInvoicesAsync),
            new { payerHint }, "Retrieve open AR invoices", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                var open = scenario.Invoices
                    .Where(i => i.Status.Equals("Open", StringComparison.OrdinalIgnoreCase))
                    .Select(ScenarioMapper.ToInvoice)
                    .ToList();
                return Task.FromResult<IReadOnlyList<Invoice>>(open);
            }, cancellationToken);

    public Task<IReadOnlyList<Invoice>> GetInvoiceHistoryAsync(string payerId, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "InvoiceTool", nameof(GetInvoiceHistoryAsync),
            new { payerId }, "Retrieve invoice history", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                var all = scenario.Invoices.Select(ScenarioMapper.ToInvoice).ToList();
                return Task.FromResult<IReadOnlyList<Invoice>>(all);
            }, cancellationToken);

    public Task<Invoice?> GetInvoiceByNumberAsync(string invoiceNumber, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "InvoiceTool", nameof(GetInvoiceByNumberAsync),
            new { invoiceNumber }, "Lookup invoice by number", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                var inv = scenario.Invoices.FirstOrDefault(i =>
                    i.InvoiceNumber.Equals(invoiceNumber, StringComparison.OrdinalIgnoreCase));
                return Task.FromResult(inv is null ? null : ScenarioMapper.ToInvoice(inv));
            }, cancellationToken);

    public Task<InvoiceStatusInfo?> GetInvoiceStatusAsync(string invoiceNumber, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "InvoiceTool", nameof(GetInvoiceStatusAsync),
            new { invoiceNumber }, "Check invoice status", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                var inv = scenario.Invoices.FirstOrDefault(i =>
                    i.InvoiceNumber.Equals(invoiceNumber, StringComparison.OrdinalIgnoreCase));
                if (inv is null) return Task.FromResult<InvoiceStatusInfo?>(null);
                var status = Enum.Parse<InvoiceStatus>(inv.Status, ignoreCase: true);
                return Task.FromResult<InvoiceStatusInfo?>(new InvoiceStatusInfo(inv.InvoiceNumber, status));
            }, cancellationToken);

    public Task<IReadOnlyList<Invoice>> GetDisputedInvoicesAsync(string payerId, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "InvoiceTool", nameof(GetDisputedInvoicesAsync),
            new { payerId }, "Check disputed invoices", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                var disputed = scenario.Invoices
                    .Where(i => i.Status.Equals("Disputed", StringComparison.OrdinalIgnoreCase))
                    .Select(ScenarioMapper.ToInvoice)
                    .ToList();
                return Task.FromResult<IReadOnlyList<Invoice>>(disputed);
            }, cancellationToken);
}
