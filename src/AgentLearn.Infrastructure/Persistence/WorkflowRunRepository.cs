using AgentLearn.Application.Persistence;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AgentLearn.Infrastructure.Persistence;

public sealed class WorkflowRunRepository(AgentLearnDbContext dbContext) : IWorkflowRunRepository
{
    public async Task<WorkflowRun> CreateAsync(WorkflowRun run, CancellationToken cancellationToken = default)
    {
        dbContext.WorkflowRuns.Add(MapToEntity(run));
        await dbContext.SaveChangesAsync(cancellationToken);
        return run;
    }

    public async Task<WorkflowRun?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.WorkflowRuns.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        return entity is null ? null : MapToDomain(entity);
    }

    public async Task<IReadOnlyList<WorkflowRun>> ListAsync(int limit = 50, CancellationToken cancellationToken = default)
    {
        var items = await dbContext.WorkflowRuns.AsNoTracking().ToListAsync(cancellationToken);
        return items.OrderByDescending(r => r.StartedAt).Take(limit).Select(MapToDomain).ToList();
    }

    public async Task UpdateAsync(WorkflowRun run, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.WorkflowRuns.FirstOrDefaultAsync(r => r.Id == run.Id, cancellationToken)
            ?? throw new InvalidOperationException($"Workflow run {run.Id} not found.");

        entity.CompletedAt = run.CompletedAt;
        entity.Status = run.Status;
        entity.Decision = run.Decision;
        entity.Confidence = run.Confidence;
        entity.ErpDocumentId = run.ErpDocumentId;
        entity.EscalationReason = run.EscalationReason;
        entity.PaymentId = run.PaymentId;
        entity.ScenarioId = run.ScenarioId;
        entity.DecisionJson = run.DecisionJson;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveEscalationAsync(EscalationRecord record, CancellationToken cancellationToken = default)
    {
        dbContext.Escalations.Add(new EscalationRecordEntity
        {
            Id = record.Id,
            WorkflowRunId = record.WorkflowRunId,
            CreatedAt = record.CreatedAt,
            Reason = record.Reason,
            SuggestedResolution = record.SuggestedResolution
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EscalationRecord>> GetEscalationsAsync(CancellationToken cancellationToken = default)
    {
        var records = await dbContext.Escalations.AsNoTracking().ToListAsync(cancellationToken);
        return records.OrderByDescending(e => e.CreatedAt).Select(e => new EscalationRecord
        {
            Id = e.Id,
            WorkflowRunId = e.WorkflowRunId,
            CreatedAt = e.CreatedAt,
            Reason = e.Reason,
            SuggestedResolution = e.SuggestedResolution
        }).ToList();
    }

    private static WorkflowRunEntity MapToEntity(WorkflowRun run) => new()
    {
        Id = run.Id,
        StartedAt = run.StartedAt,
        CompletedAt = run.CompletedAt,
        Status = run.Status,
        Decision = run.Decision,
        Confidence = run.Confidence,
        ErpDocumentId = run.ErpDocumentId,
        EscalationReason = run.EscalationReason,
        PayerId = run.PayerId,
        PaymentReference = run.PaymentReference,
        PaymentId = run.PaymentId,
        ScenarioId = run.ScenarioId,
        DecisionJson = run.DecisionJson
    };

    private static WorkflowRun MapToDomain(WorkflowRunEntity entity) => new()
    {
        Id = entity.Id,
        StartedAt = entity.StartedAt,
        CompletedAt = entity.CompletedAt,
        Status = entity.Status,
        Decision = entity.Decision,
        Confidence = entity.Confidence,
        ErpDocumentId = entity.ErpDocumentId,
        EscalationReason = entity.EscalationReason,
        PayerId = entity.PayerId,
        PaymentReference = entity.PaymentReference,
        PaymentId = entity.PaymentId,
        ScenarioId = entity.ScenarioId,
        DecisionJson = entity.DecisionJson
    };
}
