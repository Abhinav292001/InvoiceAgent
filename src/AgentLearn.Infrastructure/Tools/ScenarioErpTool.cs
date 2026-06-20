using System.Text.Json;
using AgentLearn.Application.Governance;
using AgentLearn.Application.Tools;
using AgentLearn.Domain.Entities;
using AgentLearn.Infrastructure.Governance;
using AgentLearn.Infrastructure.Persistence;
using AgentLearn.Infrastructure.Scenarios;
using Microsoft.EntityFrameworkCore;

namespace AgentLearn.Infrastructure.Tools;

public sealed class ScenarioErpTool(
    AgentLearnDbContext db,
    IScenarioContext scenarioContext,
    IToolAuditLogger auditLogger,
    IWorkflowExecutionContext workflowContext) : IErpTool
{
    public Task<ErpPostResult> ApplyPaymentAsync(PaymentApplicationRequest request, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "ErpTool", nameof(ApplyPaymentAsync),
            request, "Apply payment to ERP", async () =>
            {
                var existing = await db.PaymentApplications
                    .FirstOrDefaultAsync(p => p.IdempotencyKey == request.IdempotencyKey, cancellationToken);

                if (existing is not null)
                    return new ErpPostResult { Success = true, ErpDocumentId = existing.ErpDocumentId, Status = "Posted" };

                var docId = $"PA-{Random.Shared.Next(90000, 99999)}";
                db.PaymentApplications.Add(new PaymentApplicationEntity
                {
                    Id = Guid.NewGuid(),
                    WorkflowRunId = request.WorkflowRunId,
                    Payer = request.Payer,
                    PaymentReference = request.PaymentReference,
                    TotalAmount = request.TotalAmount,
                    Currency = request.Currency,
                    AllocationsJson = JsonSerializer.Serialize(request.Allocations),
                    IdempotencyKey = request.IdempotencyKey,
                    ErpDocumentId = docId,
                    PostedAt = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync(cancellationToken);
                return new ErpPostResult { Success = true, ErpDocumentId = docId, Status = "Posted" };
            }, cancellationToken);

    public Task<ErpPostResult> CreateAllocationAsync(IReadOnlyList<MatchAllocation> allocations, Guid workflowRunId, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "ErpTool", nameof(CreateAllocationAsync),
            new { allocations, workflowRunId }, "Create payment allocation", () =>
                Task.FromResult(new ErpPostResult { Success = true, ErpDocumentId = $"ALLOC-{Random.Shared.Next(1000, 9999)}", Status = "Allocated" }),
            cancellationToken);

    public Task<string> CreateExceptionCaseAsync(string description, Guid workflowRunId, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "ErpTool", nameof(CreateExceptionCaseAsync),
            new { description, workflowRunId }, "Create ERP exception case", () =>
                Task.FromResult($"EXC-{Random.Shared.Next(10000, 99999)}"), cancellationToken);

    public Task<string> CreateEscalationTaskAsync(string description, Guid workflowRunId, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "ErpTool", nameof(CreateEscalationTaskAsync),
            new { description, workflowRunId }, "Create ERP escalation task", () =>
                Task.FromResult($"TASK-{Random.Shared.Next(10000, 99999)}"), cancellationToken);

    public Task<bool> CheckDuplicatePaymentAsync(string invoiceNumber, string paymentReference, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "ErpTool", nameof(CheckDuplicatePaymentAsync),
            new { invoiceNumber, paymentReference }, "Check for duplicate payment", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                return Task.FromResult(scenario.DuplicatePayment);
            }, cancellationToken);

    public Task<decimal?> GetFxRateAsync(string fromCurrency, string toCurrency, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "ErpTool", nameof(GetFxRateAsync),
            new { fromCurrency, toCurrency }, "Retrieve FX rate", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                return Task.FromResult(scenario.FxRate);
            }, cancellationToken);
}
