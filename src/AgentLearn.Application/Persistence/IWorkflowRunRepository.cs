using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Persistence;

public interface IWorkflowRunRepository
{
    Task<WorkflowRun> CreateAsync(WorkflowRun run, CancellationToken cancellationToken = default);
    Task<WorkflowRun?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkflowRun>> ListAsync(int limit = 50, CancellationToken cancellationToken = default);
    Task UpdateAsync(WorkflowRun run, CancellationToken cancellationToken = default);
    Task SaveEscalationAsync(EscalationRecord record, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EscalationRecord>> GetEscalationsAsync(CancellationToken cancellationToken = default);
}
