using AgentLearn.Application.Agent;
using AgentLearn.Application.Governance;
using AgentLearn.Application.Tools;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using AgentLearn.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.Google;

namespace AgentLearn.Infrastructure.Agent;

public sealed class GeminiOrchestrator(
    GeminiKernelFactory kernelFactory,
    ArAgentToolsPluginFactory pluginFactory,
    IOptions<GeminiOptions> geminiOptions,
    IAnalystSummaryGenerator summaryGenerator,
    IAuditLogger auditLogger,
    ILogger<GeminiOrchestrator> logger) : IGeminiOrchestrator
{
    public bool IsEnabled
    {
        get
        {
            var options = geminiOptions.Value;
            return options.Enabled && !string.IsNullOrWhiteSpace(options.ApiKey);
        }
    }

    public async Task<GeminiOrchestrationResult> InvestigateAsync(
        Guid workflowRunId,
        IncomingPayment payment,
        CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            throw new InvalidOperationException("Gemini orchestrator is not enabled.");

        var state = new GeminiOrchestrationState
        {
            WorkflowRunId = workflowRunId,
            Payment = payment,
            ScenarioId = payment.ScenarioId,
            CancellationToken = cancellationToken
        };

        var plugin = pluginFactory.Create(state);
        var kernel = kernelFactory.Create(plugin);

        await auditLogger.LogAsync(workflowRunId, "Gemini agent started investigation",
            nameof(GeminiOrchestrator), StepType.System, cancellationToken: cancellationToken);

        var settings = geminiOptions.Value;
        var prompt = BuildPrompt(payment);

        var executionSettings = new GeminiPromptExecutionSettings
        {
            Temperature = 0.2,
            ToolCallBehavior = GeminiToolCallBehavior.AutoInvokeKernelFunctions
        };

        try
        {
            await GeminiApiRetry.ExecuteAsync(
                () => kernel.InvokePromptAsync(prompt, new KernelArguments(executionSettings), cancellationToken: cancellationToken),
                settings.MaxRetries,
                settings.InitialRetryDelaySeconds,
                logger,
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Gemini orchestration failed for payment {PaymentId}", payment.Id);
            throw new GeminiOrchestrationFailedException(
                "Gemini orchestration failed. If this is a rate limit, wait a minute or enable rule fallback.",
                ex)
            {
                IsRateLimited = GeminiApiRetry.IsTransientFailure(ex)
            };
        }

        var result = state.ToResult();

        if (result.Escalated && result.Decision is not null)
        {
            var summary = summaryGenerator.Generate(result.Context, result.Decision);
            await summaryGenerator.SaveAsync(summary, cancellationToken);
        }

        if (result.Decision is null)
        {
            logger.LogWarning("Gemini completed without finalize_decision for payment {PaymentId}", payment.Id);
        }
        else
        {
            logger.LogInformation(
                "Gemini orchestration complete: {Decision} at {Confidence}% (posted={Posted}, escalated={Escalated})",
                result.Decision.Decision,
                result.Decision.Confidence,
                result.PaymentApplied,
                result.Escalated);
        }

        await auditLogger.LogAsync(workflowRunId, "Audit record created",
            "GovernanceLayer", StepType.AuditComplete, cancellationToken: cancellationToken);

        return result;
    }

    private static string BuildPrompt(IncomingPayment payment) => $"""
        You are an enterprise AR cash application agent with ar_* tools.
        Minimize tool calls — only invoke what you need for this payment (avoid redundant lookups).

        Payment: {payment.SenderName}, {payment.Currency} {payment.Amount:N2}, ref {payment.PaymentReference}, payer {payment.PayerId ?? "unknown"}.

        Steps:
        1. Gather only essential context (invoices, remittance/disputes, customer/hierarchy/FX/duplicate as needed).
        2. Call finalize_decision (decision, confidence, reason, evidence, allocations JSON).
        3. AutoMatch/PartialPayment with confidence >= 80 → apply_payment; otherwise escalate_for_review.

        Decision types: AutoMatch, PartialPayment, DuplicatePayment, LikelyMatch, Escalate, FxMatch, ReviewRequired
        """;
}

public sealed class ArAgentToolsPluginFactory(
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
    public ArAgentToolsPlugin Create(GeminiOrchestrationState state) => new(
        state,
        invoiceTool,
        emailTool,
        customerTool,
        erpTool,
        escalationTool,
        auditLogger,
        workflowContext,
        timelineLogger,
        geminiOptions);
}
