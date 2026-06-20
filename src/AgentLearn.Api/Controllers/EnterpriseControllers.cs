using AgentLearn.Application.Governance;
using AgentLearn.Application.Persistence;
using AgentLearn.Application.Workflows;
using AgentLearn.Domain.Entities;
using AgentLearn.Infrastructure.Agent;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AgentLearn.Api.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentsController(
    IPaymentRepository paymentRepository,
    IWorkflowExecutor workflowExecutor) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IncomingPayment>>> GetPayments(CancellationToken cancellationToken) =>
        Ok(await paymentRepository.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<IncomingPayment>> GetPayment(Guid id, CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.GetByIdAsync(id, cancellationToken);
        return payment is null ? NotFound() : Ok(payment);
    }

    [HttpPost("{id:guid}/investigate")]
    public async Task<ActionResult<object>> Investigate(Guid id, CancellationToken cancellationToken)
    {
        var runId = await workflowExecutor.StartInvestigationAsync(id, cancellationToken);
        return Accepted(new { runId, paymentId = id, message = "Investigation started" });
    }
}

[ApiController]
[Route("api/workflows")]
public sealed class WorkflowsController(
    IWorkflowRunRepository repository,
    IPaymentRepository paymentRepository,
    IWorkflowExecutor workflowExecutor,
    Application.Agent.IAuditLogger auditLogger,
    IToolAuditLogger toolAuditLogger,
    IAnalystSummaryGenerator summaryGenerator,
    IAuditStepBroadcaster broadcaster) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WorkflowRun>>> ListRuns(CancellationToken cancellationToken) =>
        Ok(await repository.ListAsync(50, cancellationToken));

    [HttpGet("{runId:guid}")]
    public async Task<ActionResult<object>> GetRun(Guid runId, CancellationToken cancellationToken)
    {
        var run = await repository.GetByIdAsync(runId, cancellationToken);
        if (run is null) return NotFound();

        var steps = await auditLogger.GetStepsAsync(runId, cancellationToken);
        var summary = await summaryGenerator.GetByWorkflowRunAsync(runId, cancellationToken);
        AgentDecision? decision = null;
        if (!string.IsNullOrWhiteSpace(run.DecisionJson))
            decision = JsonSerializer.Deserialize<AgentDecision>(run.DecisionJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        return Ok(new { run, steps, decision, analystSummary = summary });
    }

    [HttpGet("{runId:guid}/tool-audits")]
    public async Task<ActionResult<IReadOnlyList<ToolCallAudit>>> GetToolAudits(Guid runId, CancellationToken cancellationToken) =>
        Ok(await toolAuditLogger.GetByWorkflowRunAsync(runId, cancellationToken));

    [HttpGet("{runId:guid}/steps/stream")]
    public async Task StreamSteps(Guid runId, CancellationToken cancellationToken)
    {
        Response.Headers.Append("Content-Type", "text/event-stream");
        Response.Headers.Append("Cache-Control", "no-cache");
        Response.Headers.Append("Connection", "keep-alive");

        var existing = await auditLogger.GetStepsAsync(runId, cancellationToken);
        foreach (var step in existing)
        {
            await Response.WriteAsync($"data: {JsonSerializer.Serialize(MapStep(step))}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }

        var reader = broadcaster.Subscribe(runId);
        await foreach (var step in reader.ReadAllAsync(cancellationToken))
        {
            if (existing.Any(s => s.Id == step.Id)) continue;
            await Response.WriteAsync($"data: {JsonSerializer.Serialize(MapStep(step))}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }

    [HttpPost("reconciliation")]
    public async Task<ActionResult<object>> StartReconciliation(
        [FromBody] ReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var payments = await paymentRepository.GetAllAsync(cancellationToken);
        var payment = payments.FirstOrDefault(p =>
            (!string.IsNullOrWhiteSpace(request.PayerId) && p.PayerId == request.PayerId) ||
            (!string.IsNullOrWhiteSpace(request.PaymentReference) && p.PaymentReference == request.PaymentReference));

        if (payment is null)
            return NotFound(new { error = "No matching payment in queue." });

        var runId = await workflowExecutor.StartInvestigationAsync(payment.Id, cancellationToken);
        return Ok(new { runId, paymentId = payment.Id });
    }

    private static object MapStep(AgentStep step) => new
    {
        step.Id,
        step.Timestamp,
        step.Action,
        step.Source,
        stepType = step.StepType.ToString(),
        detailJson = step.DetailJson
    };
}

[ApiController]
[Route("api/audit")]
public sealed class AuditController(IToolAuditLogger toolAuditLogger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ToolCallAudit>>> GetAuditTrail(
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default) =>
        Ok(await toolAuditLogger.GetAllAsync(limit, cancellationToken));
}

[ApiController]
[Route("api/review-queue")]
public sealed class ReviewQueueController(
    IReviewQueueService reviewQueue,
    IAnalystSummaryGenerator summaryGenerator,
    IWorkflowRunRepository workflowRepository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ReviewQueueItem>>> GetQueue(CancellationToken cancellationToken) =>
        Ok(await reviewQueue.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<object>> GetItem(Guid id, CancellationToken cancellationToken)
    {
        var item = await reviewQueue.GetByIdAsync(id, cancellationToken);
        if (item is null) return NotFound();

        var summary = await summaryGenerator.GetByWorkflowRunAsync(item.WorkflowRunId, cancellationToken);
        var run = await workflowRepository.GetByIdAsync(item.WorkflowRunId, cancellationToken);
        return Ok(new { item, analystSummary = summary, workflowRun = run });
    }

    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, [FromBody] ReviewActionRequest? body, CancellationToken cancellationToken)
    {
        await reviewQueue.ApproveAsync(id, body?.Notes, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, [FromBody] ReviewActionRequest? body, CancellationToken cancellationToken)
    {
        await reviewQueue.RejectAsync(id, body?.Notes, cancellationToken);
        return NoContent();
    }
}

public sealed record ReviewActionRequest(string? Notes);

[ApiController]
[Route("api/escalations")]
public sealed class EscalationsController(IWorkflowRunRepository repository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EscalationRecord>>> GetEscalations(CancellationToken cancellationToken) =>
        Ok(await repository.GetEscalationsAsync(cancellationToken));
}
