using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Governance;

public interface IToolAuditLogger
{
    Task LogToolCallAsync(
        Guid workflowRunId,
        string toolName,
        string method,
        object input,
        object output,
        string reason,
        long durationMs,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ToolCallAudit>> GetByWorkflowRunAsync(Guid workflowRunId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ToolCallAudit>> GetAllAsync(int limit = 100, CancellationToken cancellationToken = default);
}
