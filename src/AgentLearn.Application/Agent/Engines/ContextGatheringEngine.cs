using AgentLearn.Application.Agent;
using AgentLearn.Application.Tools;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace AgentLearn.Application.Agent.Engines;

public sealed class ContextGatheringEngine(
    IInvoiceTool invoiceTool,
    IEmailTool emailTool,
    ICustomerTool customerTool,
    IAuditLogger auditLogger,
    ILogger<ContextGatheringEngine> logger) : IContextGatheringEngine
{
    public async Task<ReconciliationContext> GatherAsync(
        Guid workflowRunId,
        ReconciliationRequest request,
        CancellationToken cancellationToken = default)
    {
        await auditLogger.LogAsync(
            workflowRunId,
            "Queried Invoice System",
            nameof(ContextGatheringEngine),
            StepType.InvoiceQuery,
            cancellationToken: cancellationToken);

        var payerHint = request.PayerId ?? "acme";
        var invoices = await invoiceTool.GetOpenInvoicesAsync(payerHint, cancellationToken);

        await auditLogger.LogAsync(
            workflowRunId,
            $"Found {invoices.Count} Open Invoices",
            nameof(ContextGatheringEngine),
            StepType.InvoiceQuery,
            new { count = invoices.Count },
            cancellationToken);

        CustomerProfile? customer = null;
        if (!string.IsNullOrWhiteSpace(request.PayerId))
        {
            customer = await customerTool.GetCustomerProfileAsync(request.PayerId, cancellationToken);
        }
        else if (invoices.Count > 0)
        {
            customer = await customerTool.ResolveCustomerByNameAsync(invoices[0].PayerName, cancellationToken);
        }

        var payerName = customer?.LegalName ?? invoices.FirstOrDefault()?.PayerName ?? "Acme Corp";

        await auditLogger.LogAsync(
            workflowRunId,
            "Searched Email Archive",
            nameof(ContextGatheringEngine),
            StepType.EmailSearch,
            cancellationToken: cancellationToken);

        var remittanceEmail = await emailTool.SearchRemittanceAdviceAsync(
            payerName,
            request.PaymentReference,
            cancellationToken);

        if (remittanceEmail is not null)
        {
            await auditLogger.LogAsync(
                workflowRunId,
                "Found Remittance Advice",
                nameof(ContextGatheringEngine),
                StepType.EmailSearch,
                new { subject = remittanceEmail.Subject },
                cancellationToken);
        }
        else
        {
            logger.LogWarning("No remittance advice found for payer {PayerName}", payerName);
        }

        return new ReconciliationContext
        {
            WorkflowRunId = workflowRunId,
            OpenInvoices = invoices,
            RemittanceEmail = remittanceEmail,
            Customer = customer
        };
    }
}
