using AgentLearn.Application.Governance;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using AgentLearn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgentLearn.Infrastructure.Governance;

public sealed class ReviewQueueService(AgentLearnDbContext db) : IReviewQueueService
{
    public async Task<ReviewQueueItem> EnqueueAsync(ReviewQueueItem item, CancellationToken cancellationToken = default)
    {
        db.ReviewQueueItems.Add(MapToEntity(item));
        await db.SaveChangesAsync(cancellationToken);
        return item;
    }

    public async Task<IReadOnlyList<ReviewQueueItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await db.ReviewQueueItems.AsNoTracking().ToListAsync(cancellationToken);
        return items.OrderByDescending(i => i.CreatedAt).Select(MapToDomain).ToList();
    }

    public async Task<ReviewQueueItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var e = await db.ReviewQueueItems.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        return e is null ? null : MapToDomain(e);
    }

    public async Task<ReviewQueueItem?> GetByWorkflowRunAsync(Guid workflowRunId, CancellationToken cancellationToken = default)
    {
        var e = await db.ReviewQueueItems.AsNoTracking()
            .FirstOrDefaultAsync(i => i.WorkflowRunId == workflowRunId, cancellationToken);
        return e is null ? null : MapToDomain(e);
    }

    public async Task ApproveAsync(Guid id, string? notes, CancellationToken cancellationToken = default)
    {
        var e = await db.ReviewQueueItems.FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Review item not found.");
        e.Status = ReviewQueueStatus.Approved;
        e.ReviewNotes = notes;
        e.ResolvedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RejectAsync(Guid id, string? notes, CancellationToken cancellationToken = default)
    {
        var e = await db.ReviewQueueItems.FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Review item not found.");
        e.Status = ReviewQueueStatus.Rejected;
        e.ReviewNotes = notes;
        e.ResolvedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    private static ReviewQueueItemEntity MapToEntity(ReviewQueueItem i) => new()
    {
        Id = i.Id,
        WorkflowRunId = i.WorkflowRunId,
        PaymentId = i.PaymentId,
        Decision = i.Decision,
        Confidence = i.Confidence,
        Status = i.Status,
        AssignedTo = i.AssignedTo,
        Priority = i.Priority,
        ReviewNotes = i.ReviewNotes,
        CreatedAt = i.CreatedAt,
        ResolvedAt = i.ResolvedAt
    };

    private static ReviewQueueItem MapToDomain(ReviewQueueItemEntity e) => new()
    {
        Id = e.Id,
        WorkflowRunId = e.WorkflowRunId,
        PaymentId = e.PaymentId,
        Decision = e.Decision,
        Confidence = e.Confidence,
        Status = e.Status,
        AssignedTo = e.AssignedTo,
        Priority = e.Priority,
        ReviewNotes = e.ReviewNotes,
        CreatedAt = e.CreatedAt,
        ResolvedAt = e.ResolvedAt
    };
}
