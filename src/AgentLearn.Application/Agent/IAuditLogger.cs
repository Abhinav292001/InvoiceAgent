using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;

namespace AgentLearn.Application.Agent;

public interface IAuditLogger
{
    Task LogAsync(
        Guid workflowRunId,
        string action,
        string source,
        StepType stepType,
        object? detail = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AgentStep>> GetStepsAsync(Guid workflowRunId, CancellationToken cancellationToken = default);
}
