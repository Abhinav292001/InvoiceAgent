using System.Text.Json;
using AgentLearn.Application.Governance;
using AgentLearn.Domain.Entities;
using AgentLearn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgentLearn.Infrastructure.Governance;

public sealed class ToolAuditLogger(AgentLearnDbContext db) : IToolAuditLogger
{
    public async Task LogToolCallAsync(
        Guid workflowRunId,
        string toolName,
        string method,
        object input,
        object output,
        string reason,
        long durationMs,
        CancellationToken cancellationToken = default)
    {
        var entity = new ToolCallAuditEntity
        {
            Id = Guid.NewGuid(),
            WorkflowRunId = workflowRunId,
            ToolName = toolName,
            Method = method,
            InputJson = JsonSerializer.Serialize(input),
            OutputJson = JsonSerializer.Serialize(output),
            Reason = reason,
            DurationMs = durationMs,
            Timestamp = DateTimeOffset.UtcNow
        };

        db.ToolCallAudits.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ToolCallAudit>> GetByWorkflowRunAsync(Guid workflowRunId, CancellationToken cancellationToken = default)
    {
        var items = await db.ToolCallAudits.AsNoTracking()
            .Where(t => t.WorkflowRunId == workflowRunId)
            .ToListAsync(cancellationToken);

        return items.OrderBy(t => t.Timestamp).Select(Map).ToList();
    }

    public async Task<IReadOnlyList<ToolCallAudit>> GetAllAsync(int limit = 100, CancellationToken cancellationToken = default)
    {
        var items = await db.ToolCallAudits.AsNoTracking().ToListAsync(cancellationToken);
        return items.OrderByDescending(t => t.Timestamp).Take(limit).Select(Map).ToList();
    }

    private static ToolCallAudit Map(ToolCallAuditEntity e) => new()
    {
        Id = e.Id,
        WorkflowRunId = e.WorkflowRunId,
        ToolName = e.ToolName,
        Method = e.Method,
        InputJson = e.InputJson,
        OutputJson = e.OutputJson,
        Reason = e.Reason,
        DurationMs = e.DurationMs,
        Timestamp = e.Timestamp
    };
}
