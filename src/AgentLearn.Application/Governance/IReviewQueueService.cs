using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;

namespace AgentLearn.Application.Governance;

public interface IReviewQueueService
{
    Task<ReviewQueueItem> EnqueueAsync(ReviewQueueItem item, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReviewQueueItem>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ReviewQueueItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ReviewQueueItem?> GetByWorkflowRunAsync(Guid workflowRunId, CancellationToken cancellationToken = default);
    Task ApproveAsync(Guid id, string? notes, CancellationToken cancellationToken = default);
    Task RejectAsync(Guid id, string? notes, CancellationToken cancellationToken = default);
}
