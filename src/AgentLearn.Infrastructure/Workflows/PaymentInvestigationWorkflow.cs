using System.Text.Json;
using AgentLearn.Application.Agent;
using AgentLearn.Application.Governance;
using AgentLearn.Application.Options;
using AgentLearn.Application.Persistence;
using AgentLearn.Application.Tools;
using AgentLearn.Application.Workflows;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using AgentLearn.Infrastructure.Agent;
using AgentLearn.Infrastructure.Options;
using AgentLearn.Infrastructure.Scenarios;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AgentLearn.Infrastructure.Workflows;

public sealed class PaymentInvestigationWorkflow(
    IWorkflowRunRepository repository,
    IPaymentRepository paymentRepository,
    IScenarioProvider scenarioProvider,
    IScenarioContext scenarioContext,
    IWorkflowExecutionContext executionContext,
    IGeminiOrchestrator geminiOrchestrator,
    IInvestigationEngine investigationEngine,
    IEnterpriseDecisionEngine decisionEngine,
    IEnterpriseActionEngine actionEngine,
    IEscalationTool escalationTool,
    IAnalystSummaryGenerator summaryGenerator,
    IAuditLogger auditLogger,
    IOptions<AgentOptions> options,
    IOptions<GeminiOptions> geminiOptions,
    ILogger<PaymentInvestigationWorkflow> logger) : IPaymentInvestigationWorkflow
{
    private const int StepDelayMs = 150;

    public async Task<WorkflowRun> RunAsync(Guid paymentId, Guid? existingRunId = null, CancellationToken cancellationToken = default)
    {
        var payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken)
            ?? throw new InvalidOperationException($"Payment {paymentId} not found.");

        var scenario = scenarioProvider.GetByScenarioId(payment.ScenarioId)
            ?? throw new InvalidOperationException($"Scenario {payment.ScenarioId} not found.");

        scenarioContext.SetScenario(scenario);
        payment.Status = PaymentStatus.Investigating;
        await paymentRepository.UpdateAsync(payment, cancellationToken);

        WorkflowRun run;
        if (existingRunId.HasValue)
        {
            run = await repository.GetByIdAsync(existingRunId.Value, cancellationToken)
                ?? throw new InvalidOperationException($"Run {existingRunId} not found.");
        }
        else
        {
            run = new WorkflowRun
            {
                StartedAt = DateTimeOffset.UtcNow,
                PayerId = payment.PayerId,
                PaymentReference = payment.PaymentReference,
                PaymentId = paymentId,
                ScenarioId = payment.ScenarioId
            };
            await repository.CreateAsync(run, cancellationToken);
        }
        executionContext.WorkflowRunId = run.Id;

        try
        {
            await LogStep(run.Id, "Payment received", nameof(PaymentInvestigationWorkflow), StepType.PaymentReceived,
                new { payment.SenderName, payment.Amount, payment.Currency }, cancellationToken);
            await Delay(cancellationToken);

            if (geminiOrchestrator.IsEnabled)
            {
                await RunGeminiOrchestrationAsync(run, payment, cancellationToken);
            }
            else
            {
                await RunRuleBasedInvestigationAsync(run, payment, paymentId, cancellationToken);
            }

            run.CompletedAt = DateTimeOffset.UtcNow;
            await repository.UpdateAsync(run, cancellationToken);
            await paymentRepository.UpdateAsync(payment, cancellationToken);
            return run;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Investigation failed for payment {PaymentId}", paymentId);
            run.Status = WorkflowRunStatus.Failed;
            run.EscalationReason = ex.Message;
            run.CompletedAt = DateTimeOffset.UtcNow;
            payment.Status = PaymentStatus.Failed;
            await repository.UpdateAsync(run, cancellationToken);
            await paymentRepository.UpdateAsync(payment, cancellationToken);
            throw;
        }
        finally
        {
            scenarioContext.Clear();
            executionContext.WorkflowRunId = null;
        }
    }

    private async Task RunGeminiOrchestrationAsync(
        WorkflowRun run,
        IncomingPayment payment,
        CancellationToken cancellationToken)
    {
        await LogStep(run.Id, "Gemini orchestrating tools", nameof(GeminiOrchestrator), StepType.System,
            cancellationToken: cancellationToken);
        await Delay(cancellationToken);

        try
        {
            var result = await geminiOrchestrator.InvestigateAsync(run.Id, payment, cancellationToken);
            ApplyOrchestrationResult(run, payment, result);
        }
        catch (GeminiOrchestrationFailedException ex) when (geminiOptions.Value.FallbackToRulesOnFailure)
        {
            logger.LogWarning(ex,
                "Gemini failed for payment {PaymentId} (rateLimited={RateLimited}); falling back to rule engine",
                payment.Id, ex.IsRateLimited);

            await LogStep(run.Id,
                ex.IsRateLimited
                    ? "Gemini rate limited — falling back to rule engine"
                    : "Gemini unavailable — falling back to rule engine",
                nameof(PaymentInvestigationWorkflow), StepType.System, cancellationToken: cancellationToken);

            await RunRuleBasedInvestigationAsync(run, payment, payment.Id, cancellationToken);
        }
    }

    private static void ApplyOrchestrationResult(WorkflowRun run, IncomingPayment payment, GeminiOrchestrationResult result)
    {
        run.Decision = result.Decision.Decision;
        run.Confidence = result.Decision.Confidence;
        run.DecisionJson = JsonSerializer.Serialize(result.Decision);

        if (result.PaymentApplied)
        {
            run.Status = WorkflowRunStatus.Posted;
            run.ErpDocumentId = result.ErpDocumentId;
            payment.Status = PaymentStatus.Posted;
        }
        else if (result.Escalated)
        {
            run.Status = WorkflowRunStatus.Escalated;
            run.EscalationReason = result.Decision.Reason;
            payment.Status = PaymentStatus.Escalated;
        }
        else
        {
            run.Status = WorkflowRunStatus.Escalated;
            run.EscalationReason = "Gemini finalized decision but did not apply payment or escalate.";
            payment.Status = PaymentStatus.Escalated;
        }
    }

    private async Task RunRuleBasedInvestigationAsync(
        WorkflowRun run,
        IncomingPayment payment,
        Guid paymentId,
        CancellationToken cancellationToken)
    {
        await LogStep(run.Id, "Querying invoice system", "InvoiceTool", StepType.InvoiceQuery, cancellationToken: cancellationToken);
        await Delay(cancellationToken);

        var context = await investigationEngine.InvestigateAsync(run.Id, payment, cancellationToken);

        await LogStep(run.Id, $"Found {context.OpenInvoices.Count} open invoices", "InvestigationEngine",
            StepType.InvoiceQuery, new { count = context.OpenInvoices.Count }, cancellationToken);
        await Delay(cancellationToken);

        await LogStep(run.Id, "Searching remittance emails", "EmailTool", StepType.EmailSearch, cancellationToken: cancellationToken);
        await Delay(cancellationToken);

        if (context.RemittanceEmail is not null)
            await LogStep(run.Id, "Found payment advice", "EmailTool", StepType.EmailSearch,
                new { subject = context.RemittanceEmail.Subject }, cancellationToken);
        else
            await LogStep(run.Id, "No remittance advice found", "EmailTool", StepType.EmailSearch, cancellationToken: cancellationToken);
        await Delay(cancellationToken);

        await LogStep(run.Id, "Calculating allocations", "DecisionLayer", StepType.Allocation, cancellationToken: cancellationToken);
        await Delay(cancellationToken);

        var decision = await decisionEngine.DecideAsync(context, cancellationToken);
        run.Decision = decision.Decision;
        run.Confidence = decision.Confidence;
        run.DecisionJson = JsonSerializer.Serialize(decision);

        await LogStep(run.Id, "Decision generated", "DecisionLayer", StepType.Decision,
            new
            {
                decision = decision.Decision.ToString(),
                confidence = decision.Confidence,
                reason = decision.Reason,
                evidence = decision.Evidence,
                recommendedAction = decision.RecommendedAction
            }, cancellationToken);
        await Delay(cancellationToken);

        var threshold = options.Value.AutoPostConfidenceThreshold;
        var canAutoAct = decision.Decision switch
        {
            MatchDecisionType.AutoMatch => decision.Confidence >= threshold,
            MatchDecisionType.PartialPayment => decision.Confidence >= 80,
            _ => false
        };

        if (canAutoAct)
        {
            await LogStep(run.Id, "Posting to ERP", "ActionEngine", StepType.ErpPost, cancellationToken: cancellationToken);
            var erpResult = await actionEngine.ExecuteAsync(run.Id, context, decision, cancellationToken);

            if (erpResult?.Success == true)
            {
                run.Status = WorkflowRunStatus.Posted;
                run.ErpDocumentId = erpResult.ErpDocumentId;
                payment.Status = PaymentStatus.Posted;
            }
            else
            {
                await Escalate(run, payment, context, decision, "ERP post failed", cancellationToken);
            }
        }
        else
        {
            await LogStep(run.Id, "Creating exception case", "EscalationTool", StepType.Escalation, cancellationToken: cancellationToken);
            await escalationTool.CreateErpEscalationAsync(run.Id, decision, cancellationToken);
            await escalationTool.CreateReviewItemAsync(run.Id, paymentId, decision, cancellationToken);

            var summary = summaryGenerator.Generate(context, decision);
            await summaryGenerator.SaveAsync(summary, cancellationToken);

            run.Status = WorkflowRunStatus.Escalated;
            run.EscalationReason = decision.Reason;
            payment.Status = PaymentStatus.Escalated;
        }

        await LogStep(run.Id, "Audit record created", "GovernanceLayer", StepType.AuditComplete, cancellationToken: cancellationToken);
    }

    private async Task Escalate(WorkflowRun run, IncomingPayment payment, InvestigationContext context,
        AgentDecision decision, string reason, CancellationToken cancellationToken)
    {
        await escalationTool.CreateReviewItemAsync(run.Id, payment.Id, decision, cancellationToken);
        var summary = summaryGenerator.Generate(context, decision);
        await summaryGenerator.SaveAsync(summary, cancellationToken);
        run.Status = WorkflowRunStatus.Escalated;
        run.EscalationReason = reason;
        payment.Status = PaymentStatus.Escalated;
    }

    private async Task LogStep(Guid runId, string action, string source, StepType type, object? detail = null, CancellationToken cancellationToken = default) =>
        await auditLogger.LogAsync(runId, action, source, type, detail, cancellationToken);

    private static async Task Delay(CancellationToken cancellationToken) =>
        await Task.Delay(StepDelayMs, cancellationToken);
}
