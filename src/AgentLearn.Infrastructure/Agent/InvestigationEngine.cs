using AgentLearn.Application.Agent;
using AgentLearn.Application.Tools;
using AgentLearn.Domain.Entities;
using AgentLearn.Infrastructure.Agent;
using AgentLearn.Infrastructure.Scenarios;

namespace AgentLearn.Infrastructure.Agent;

public sealed class InvestigationEngine(
    IInvoiceTool invoiceTool,
    IEmailTool emailTool,
    ICustomerTool customerTool,
    IErpTool erpTool,
    IScenarioContext scenarioContext) : IInvestigationEngine
{
    public async Task<InvestigationContext> InvestigateAsync(
        Guid workflowRunId,
        IncomingPayment payment,
        CancellationToken cancellationToken = default)
    {
        var scenario = scenarioContext.Current
            ?? throw new InvalidOperationException("Scenario not loaded for investigation.");

        var payerHint = payment.PayerId ?? payment.SenderName;

        var openInvoices = await invoiceTool.GetOpenInvoicesAsync(payerHint, cancellationToken);
        var history = payment.PayerId is not null
            ? await invoiceTool.GetInvoiceHistoryAsync(payment.PayerId, cancellationToken)
            : [];
        var disputed = payment.PayerId is not null
            ? await invoiceTool.GetDisputedInvoicesAsync(payment.PayerId, cancellationToken)
            : [];

        var remittance = await emailTool.SearchRemittanceAdviceAsync(payment.SenderName, payment.PaymentReference, cancellationToken);
        var dispute = await emailTool.SearchDisputeEmailsAsync(payment.SenderName, cancellationToken);
        var correspondence = await emailTool.SearchCustomerCorrespondenceAsync(payment.SenderName, null, cancellationToken);

        CustomerProfile? customer = null;
        if (!string.IsNullOrWhiteSpace(payment.PayerId))
            customer = await customerTool.GetCustomerProfileAsync(payment.PayerId, cancellationToken);
        customer ??= await customerTool.ResolveCustomerByNameAsync(payment.SenderName, cancellationToken);

        CustomerHierarchy? hierarchy = null;
        CreditStatus? credit = null;
        PaymentBehavior? behavior = null;

        if (customer is not null)
        {
            hierarchy = await customerTool.GetCustomerHierarchyAsync(customer.PayerId, cancellationToken);
            credit = await customerTool.GetCreditStatusAsync(customer.PayerId, cancellationToken);
            behavior = await customerTool.GetPaymentBehaviorAsync(customer.PayerId, cancellationToken);
        }

        decimal? fxRate = null;
        if (payment.Currency != "USD")
            fxRate = await erpTool.GetFxRateAsync(payment.Currency, "USD", cancellationToken);

        var duplicate = false;
        foreach (var inv in openInvoices.Concat(history))
        {
            if (await erpTool.CheckDuplicatePaymentAsync(inv.InvoiceNumber, payment.PaymentReference, cancellationToken))
            {
                duplicate = true;
                break;
            }
        }

        RemittanceAdvice? parsed = null;
        if (remittance is not null)
            parsed = RemittanceParser.Parse(remittance.Body);

        return new InvestigationContext
        {
            WorkflowRunId = workflowRunId,
            Payment = payment,
            ScenarioId = scenario.Id,
            OpenInvoices = openInvoices,
            InvoiceHistory = history,
            DisputedInvoices = disputed,
            RemittanceEmail = remittance,
            DisputeEmail = dispute,
            Correspondence = correspondence,
            Customer = customer,
            Hierarchy = hierarchy,
            Credit = credit,
            PaymentBehavior = behavior,
            ParsedRemittance = parsed,
            FxRate = fxRate,
            DuplicateDetected = duplicate
        };
    }
}
