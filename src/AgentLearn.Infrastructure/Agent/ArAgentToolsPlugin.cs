using System.ComponentModel;
using System.Text.Json;
using AgentLearn.Application.Agent;
using AgentLearn.Application.Governance;
using AgentLearn.Application.Tools;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using AgentLearn.Infrastructure;
using AgentLearn.Infrastructure.Governance;
using AgentLearn.Infrastructure.Options;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;

namespace AgentLearn.Infrastructure.Agent;

public sealed class ArAgentToolsPlugin
{
    private readonly GeminiOrchestrationState _state;
    private readonly IInvoiceTool _invoiceTool;
    private readonly IEmailTool _emailTool;
    private readonly ICustomerTool _customerTool;
    private readonly IErpTool _erpTool;
    private readonly IEscalationTool _escalationTool;
    private readonly IToolAuditLogger _auditLogger;
    private readonly IWorkflowExecutionContext _workflowContext;
    private readonly IAuditLogger _timelineLogger;
    private readonly int _interToolDelayMs;

    public ArAgentToolsPlugin(
        GeminiOrchestrationState state,
        IInvoiceTool invoiceTool,
        IEmailTool emailTool,
        ICustomerTool customerTool,
        IErpTool erpTool,
        IEscalationTool escalationTool,
        IToolAuditLogger auditLogger,
        IWorkflowExecutionContext workflowContext,
        IAuditLogger timelineLogger,
        IOptions<GeminiOptions> geminiOptions)
    {
        _state = state;
        _invoiceTool = invoiceTool;
        _emailTool = emailTool;
        _customerTool = customerTool;
        _erpTool = erpTool;
        _escalationTool = escalationTool;
        _auditLogger = auditLogger;
        _workflowContext = workflowContext;
        _timelineLogger = timelineLogger;
        _interToolDelayMs = geminiOptions.Value.InterToolDelayMs;
    }

    public void Register(Kernel kernel) =>
        kernel.ImportPluginFromObject(this, "ar");

    [KernelFunction("get_open_invoices")]
    [Description("Retrieve open accounts-receivable invoices for a payer hint (customer name or payer id).")]
    public async Task<string> GetOpenInvoicesAsync(
        [Description("Customer name or payer id")] string payerHint)
    {
        var invoices = await InvokeAsync("InvoiceTool", nameof(GetOpenInvoicesAsync),
            new { payerHint }, "Retrieve open AR invoices",
            () => _invoiceTool.GetOpenInvoicesAsync(payerHint, _state.CancellationToken));

        _state.OpenInvoices.Clear();
        _state.OpenInvoices.AddRange(invoices);
        await LogTimeline($"Found {invoices.Count} open invoices", "InvoiceTool", StepType.InvoiceQuery,
            new { count = invoices.Count });
        return JsonSerializer.Serialize(invoices);
    }

    [KernelFunction("get_invoice_history")]
    [Description("Retrieve invoice history for a payer id.")]
    public async Task<string> GetInvoiceHistoryAsync(
        [Description("Payer id")] string payerId)
    {
        var invoices = await InvokeAsync("InvoiceTool", nameof(GetInvoiceHistoryAsync),
            new { payerId }, "Retrieve invoice history",
            () => _invoiceTool.GetInvoiceHistoryAsync(payerId, _state.CancellationToken));

        _state.InvoiceHistory.Clear();
        _state.InvoiceHistory.AddRange(invoices);
        return JsonSerializer.Serialize(invoices);
    }

    [KernelFunction("get_invoice_status")]
    [Description("Check whether an invoice is Open, Closed, or Disputed.")]
    public Task<string> GetInvoiceStatusAsync(
        [Description("Invoice number e.g. INV-2001")] string invoiceNumber) =>
        InvokeAsync("InvoiceTool", nameof(GetInvoiceStatusAsync),
            new { invoiceNumber }, "Check invoice status",
            async () =>
            {
                var status = await _invoiceTool.GetInvoiceStatusAsync(invoiceNumber, _state.CancellationToken);
                return JsonSerializer.Serialize(status);
            });

    [KernelFunction("get_disputed_invoices")]
    [Description("Retrieve disputed invoices for a payer.")]
    public async Task<string> GetDisputedInvoicesAsync(
        [Description("Payer id")] string payerId)
    {
        var invoices = await InvokeAsync("InvoiceTool", nameof(GetDisputedInvoicesAsync),
            new { payerId }, "Check disputed invoices",
            () => _invoiceTool.GetDisputedInvoicesAsync(payerId, _state.CancellationToken));

        _state.DisputedInvoices.Clear();
        _state.DisputedInvoices.AddRange(invoices);
        return JsonSerializer.Serialize(invoices);
    }

    [KernelFunction("search_remittance_advice")]
    [Description("Search email archive for remittance / payment advice.")]
    public async Task<string> SearchRemittanceAdviceAsync(
        [Description("Payer or sender name")] string payer,
        [Description("Payment reference")] string? paymentReference = null)
    {
        var result = await InvokeAsync("EmailTool", nameof(SearchRemittanceAdviceAsync),
            new { payer, paymentReference }, "Search remittance emails",
            () => _emailTool.SearchRemittanceAdviceAsync(payer, paymentReference, _state.CancellationToken));

        _state.RemittanceEmail = result;
        await LogTimeline(result is null ? "No remittance advice found" : "Found payment advice",
            "EmailTool", StepType.EmailSearch,
            result is null ? null : new { subject = result.Subject });
        return JsonSerializer.Serialize(result);
    }

    [KernelFunction("search_dispute_emails")]
    [Description("Search for customer dispute emails related to invoicing or payment deductions.")]
    public async Task<string> SearchDisputeEmailsAsync(
        [Description("Payer or sender name")] string payer)
    {
        var result = await InvokeAsync("EmailTool", nameof(SearchDisputeEmailsAsync),
            new { payer }, "Search dispute emails",
            () => _emailTool.SearchDisputeEmailsAsync(payer, _state.CancellationToken));

        _state.DisputeEmail = result;
        return JsonSerializer.Serialize(result);
    }

    [KernelFunction("resolve_customer_by_name")]
    [Description("Resolve a customer profile from sender/payer name.")]
    public async Task<string> ResolveCustomerByNameAsync(
        [Description("Sender or payer name")] string payerName)
    {
        var customer = await InvokeAsync("CustomerTool", nameof(ResolveCustomerByNameAsync),
            new { payerName }, "Resolve customer by name",
            () => _customerTool.ResolveCustomerByNameAsync(payerName, _state.CancellationToken));

        _state.Customer ??= customer;
        return JsonSerializer.Serialize(customer);
    }

    [KernelFunction("get_customer_hierarchy")]
    [Description("Get corporate hierarchy (parent company and subsidiaries) for a customer.")]
    public async Task<string> GetCustomerHierarchyAsync(
        [Description("Customer payer id")] string customerId)
    {
        var hierarchy = await InvokeAsync("CustomerTool", nameof(GetCustomerHierarchyAsync),
            new { customerId }, "Lookup customer hierarchy",
            () => _customerTool.GetCustomerHierarchyAsync(customerId, _state.CancellationToken));

        _state.Hierarchy = hierarchy;
        await LogTimeline("Customer hierarchy reviewed", "CustomerTool", StepType.CustomerLookup);
        return JsonSerializer.Serialize(hierarchy);
    }

    [KernelFunction("get_payment_behavior")]
    [Description("Retrieve customer payment behavior (average days to pay, partial payment history).")]
    public async Task<string> GetPaymentBehaviorAsync(
        [Description("Customer payer id")] string customerId)
    {
        var behavior = await InvokeAsync("CustomerTool", nameof(GetPaymentBehaviorAsync),
            new { customerId }, "Review payment behavior",
            () => _customerTool.GetPaymentBehaviorAsync(customerId, _state.CancellationToken));

        _state.PaymentBehavior = behavior;
        return JsonSerializer.Serialize(behavior);
    }

    [KernelFunction("check_duplicate_payment")]
    [Description("Check ERP for duplicate payment against an invoice and payment reference.")]
    public async Task<string> CheckDuplicatePaymentAsync(
        [Description("Invoice number")] string invoiceNumber,
        [Description("Payment reference")] string paymentReference)
    {
        var duplicate = await InvokeAsync("ErpTool", nameof(CheckDuplicatePaymentAsync),
            new { invoiceNumber, paymentReference }, "Duplicate payment check",
            () => _erpTool.CheckDuplicatePaymentAsync(invoiceNumber, paymentReference, _state.CancellationToken));

        if (duplicate)
            _state.DuplicateDetected = true;

        return JsonSerializer.Serialize(new { duplicate });
    }

    [KernelFunction("get_fx_rate")]
    [Description("Get FX conversion rate between currencies.")]
    public async Task<string> GetFxRateAsync(
        [Description("From currency e.g. EUR")] string fromCurrency,
        [Description("To currency e.g. USD")] string toCurrency)
    {
        var rate = await InvokeAsync("ErpTool", nameof(GetFxRateAsync),
            new { fromCurrency, toCurrency }, "FX rate lookup",
            () => _erpTool.GetFxRateAsync(fromCurrency, toCurrency, _state.CancellationToken));

        _state.FxRate = rate;
        return JsonSerializer.Serialize(new { fromCurrency, toCurrency, rate });
    }

    [KernelFunction("finalize_decision")]
    [Description("Record the final structured investigation decision before taking action.")]
    public async Task<string> FinalizeDecisionAsync(
        [Description("Decision type: AutoMatch, PartialPayment, DuplicatePayment, LikelyMatch, Escalate, FxMatch, or ReviewRequired")]
        string decision,
        [Description("Confidence 0-100")] int confidence,
        [Description("One-sentence reason")] string reason,
        [Description("Recommended next action")] string recommendedAction,
        [Description("Evidence facts reviewed")] string[] evidence,
        [Description("Optional JSON array of allocations: [{\"invoiceNumber\":\"INV-1\",\"amount\":1000}]")]
        string? allocationsJson = null)
    {
        var allocations = ParseAllocations(allocationsJson);
        _state.Decision = new AgentDecision
        {
            Decision = ParseDecision(decision),
            Confidence = Math.Clamp(confidence, 0, 100),
            Reason = reason,
            RecommendedAction = recommendedAction,
            Evidence = evidence ?? [],
            Allocations = allocations
        };

        await LogTimeline("Decision generated", "GeminiAgent", StepType.Decision, new
        {
            decision = _state.Decision.Decision.ToString(),
            confidence = _state.Decision.Confidence,
            reason = _state.Decision.Reason,
            evidence = _state.Decision.Evidence,
            recommendedAction = _state.Decision.RecommendedAction
        });

        return JsonSerializer.Serialize(new { success = true, decision = _state.Decision.Decision.ToString() });
    }

    [KernelFunction("apply_payment")]
    [Description("Apply payment allocations to ERP. Call only when decision is AutoMatch or PartialPayment with sufficient confidence.")]
    public async Task<string> ApplyPaymentAsync(
        [Description("JSON array of allocations [{\"invoiceNumber\":\"INV-1\",\"amount\":1000}]")]
        string allocationsJson)
    {
        var allocations = ParseAllocations(allocationsJson);
        var request = new PaymentApplicationRequest
        {
            WorkflowRunId = _state.WorkflowRunId,
            Payer = _state.Customer?.LegalName ?? _state.Payment.SenderName,
            PaymentReference = _state.Payment.PaymentReference,
            TotalAmount = _state.Payment.Amount,
            Currency = _state.Payment.Currency,
            Allocations = allocations,
            IdempotencyKey = _state.WorkflowRunId.ToString()
        };

        var result = await InvokeAsync("ErpTool", nameof(ApplyPaymentAsync),
            request, "Apply payment to ERP",
            () => _erpTool.ApplyPaymentAsync(request, _state.CancellationToken));

        if (result.Success)
        {
            _state.PaymentApplied = true;
            _state.ErpDocumentId = result.ErpDocumentId;
            await LogTimeline("Posted to ERP", "ActionEngine", StepType.ErpPost,
                new { erpDocumentId = result.ErpDocumentId, status = result.Status });
        }

        return JsonSerializer.Serialize(result);
    }

    [KernelFunction("escalate_for_review")]
    [Description("Escalate the payment for human review. Creates ERP exception and review queue item.")]
    public async Task<string> EscalateForReviewAsync(
        [Description("Escalation reason for the analyst")] string reason)
    {
        var decision = _state.Decision ?? new AgentDecision
        {
            Decision = MatchDecisionType.Escalate,
            Confidence = 50,
            Reason = reason,
            RecommendedAction = "Analyst review required",
            Evidence = []
        };

        if (_state.Decision is null)
            _state.Decision = decision;

        var activeDecision = _state.Decision;

        await InvokeAsync("EscalationTool", nameof(IEscalationTool.CreateErpEscalationAsync),
            new { reason }, "Create ERP escalation",
            () => _escalationTool.CreateErpEscalationAsync(_state.WorkflowRunId, activeDecision, _state.CancellationToken));

        await InvokeAsync("EscalationTool", nameof(IEscalationTool.CreateReviewItemAsync),
            new { reason }, "Create review queue item",
            () => _escalationTool.CreateReviewItemAsync(
                _state.WorkflowRunId, _state.Payment.Id, activeDecision, _state.CancellationToken));

        _state.Escalated = true;
        await LogTimeline("Creating exception case", "EscalationTool", StepType.Escalation, new { reason });
        return JsonSerializer.Serialize(new { success = true, escalated = true });
    }

    private async Task<T> InvokeAsync<T>(
        string toolName,
        string method,
        object input,
        string reason,
        Func<Task<T>> action)
    {
        if (_interToolDelayMs > 0)
            await Task.Delay(_interToolDelayMs, _state.CancellationToken);

        return await ToolAuditHelper.AuditAsync(
            _auditLogger, _workflowContext, toolName, method, input, reason, action, _state.CancellationToken);
    }

    private async Task LogTimeline(string action, string source, StepType stepType, object? detail = null) =>
        await _timelineLogger.LogAsync(
            _state.WorkflowRunId, action, source, stepType, detail, _state.CancellationToken);

    private static List<MatchAllocation> ParseAllocations(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        try
        {
            return JsonSerializer.Deserialize<List<MatchAllocation>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static MatchDecisionType ParseDecision(string value)
    {
        var normalized = value.Replace("_", "", StringComparison.OrdinalIgnoreCase);
        return normalized.ToUpperInvariant() switch
        {
            "AUTOMATCH" => MatchDecisionType.AutoMatch,
            "PARTIALPAYMENT" => MatchDecisionType.PartialPayment,
            "DUPLICATEPAYMENT" => MatchDecisionType.DuplicatePayment,
            "LIKELYMATCH" => MatchDecisionType.LikelyMatch,
            "ESCALATE" => MatchDecisionType.Escalate,
            "FXMATCH" => MatchDecisionType.FxMatch,
            "REVIEWREQUIRED" => MatchDecisionType.ReviewRequired,
            _ => Enum.TryParse<MatchDecisionType>(value, ignoreCase: true, out var parsed)
                ? parsed
                : MatchDecisionType.ReviewRequired
        };
    }
}
