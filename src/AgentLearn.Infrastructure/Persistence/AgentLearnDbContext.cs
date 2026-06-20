using AgentLearn.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AgentLearn.Infrastructure.Persistence;

public sealed class AgentLearnDbContext(DbContextOptions<AgentLearnDbContext> options) : DbContext(options)
{
    public DbSet<WorkflowRunEntity> WorkflowRuns => Set<WorkflowRunEntity>();
    public DbSet<AgentStepEntity> AgentSteps => Set<AgentStepEntity>();
    public DbSet<EscalationRecordEntity> Escalations => Set<EscalationRecordEntity>();
    public DbSet<PaymentApplicationEntity> PaymentApplications => Set<PaymentApplicationEntity>();
    public DbSet<IncomingPaymentEntity> IncomingPayments => Set<IncomingPaymentEntity>();
    public DbSet<ToolCallAuditEntity> ToolCallAudits => Set<ToolCallAuditEntity>();
    public DbSet<AnalystSummaryEntity> AnalystSummaries => Set<AnalystSummaryEntity>();
    public DbSet<ReviewQueueItemEntity> ReviewQueueItems => Set<ReviewQueueItemEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkflowRunEntity>(e => { e.HasKey(x => x.Id); e.HasIndex(x => x.StartedAt); });
        modelBuilder.Entity<AgentStepEntity>(e => { e.HasKey(x => x.Id); e.HasIndex(x => x.WorkflowRunId); });
        modelBuilder.Entity<EscalationRecordEntity>(e => { e.HasKey(x => x.Id); e.HasIndex(x => x.WorkflowRunId); });
        modelBuilder.Entity<PaymentApplicationEntity>(e => { e.HasKey(x => x.Id); e.HasIndex(x => x.IdempotencyKey).IsUnique(); });
        modelBuilder.Entity<IncomingPaymentEntity>(e => { e.HasKey(x => x.Id); e.HasIndex(x => x.ScenarioId); });
        modelBuilder.Entity<ToolCallAuditEntity>(e => { e.HasKey(x => x.Id); e.HasIndex(x => x.WorkflowRunId); e.HasIndex(x => x.Timestamp); });
        modelBuilder.Entity<AnalystSummaryEntity>(e => { e.HasKey(x => x.Id); e.HasIndex(x => x.WorkflowRunId); });
        modelBuilder.Entity<ReviewQueueItemEntity>(e => { e.HasKey(x => x.Id); e.HasIndex(x => x.WorkflowRunId); });
    }
}

public sealed class WorkflowRunEntity
{
    public Guid Id { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public WorkflowRunStatus Status { get; set; }
    public MatchDecisionType? Decision { get; set; }
    public int? Confidence { get; set; }
    public string? ErpDocumentId { get; set; }
    public string? EscalationReason { get; set; }
    public string? PayerId { get; set; }
    public string? PaymentReference { get; set; }
    public Guid? PaymentId { get; set; }
    public string? ScenarioId { get; set; }
    public string? DecisionJson { get; set; }
}

public sealed class AgentStepEntity
{
    public Guid Id { get; set; }
    public Guid WorkflowRunId { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public string Action { get; set; } = "";
    public string Source { get; set; } = "";
    public StepType StepType { get; set; }
    public string? DetailJson { get; set; }
}

public sealed class EscalationRecordEntity
{
    public Guid Id { get; set; }
    public Guid WorkflowRunId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string Reason { get; set; } = "";
    public string? SuggestedResolution { get; set; }
}

public sealed class PaymentApplicationEntity
{
    public Guid Id { get; set; }
    public Guid WorkflowRunId { get; set; }
    public string Payer { get; set; } = "";
    public string PaymentReference { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "USD";
    public string AllocationsJson { get; set; } = "[]";
    public string IdempotencyKey { get; set; } = "";
    public string ErpDocumentId { get; set; } = "";
    public DateTimeOffset PostedAt { get; set; }
}

public sealed class IncomingPaymentEntity
{
    public Guid Id { get; set; }
    public string ScenarioId { get; set; } = "";
    public string SenderName { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string PaymentReference { get; set; } = "";
    public string? PayerId { get; set; }
    public PaymentStatus Status { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}

public sealed class ToolCallAuditEntity
{
    public Guid Id { get; set; }
    public Guid WorkflowRunId { get; set; }
    public string ToolName { get; set; } = "";
    public string Method { get; set; } = "";
    public string InputJson { get; set; } = "";
    public string OutputJson { get; set; } = "";
    public string Reason { get; set; } = "";
    public long DurationMs { get; set; }
    public DateTimeOffset Timestamp { get; set; }
}

public sealed class AnalystSummaryEntity
{
    public Guid Id { get; set; }
    public Guid WorkflowRunId { get; set; }
    public string Summary { get; set; } = "";
    public string EvidenceJson { get; set; } = "[]";
    public string InvoicesJson { get; set; } = "[]";
    public string CustomerHistoryJson { get; set; } = "[]";
    public string SuggestedAction { get; set; } = "";
    public RiskLevel RiskLevel { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class ReviewQueueItemEntity
{
    public Guid Id { get; set; }
    public Guid WorkflowRunId { get; set; }
    public Guid PaymentId { get; set; }
    public MatchDecisionType Decision { get; set; }
    public int Confidence { get; set; }
    public ReviewQueueStatus Status { get; set; }
    public string? AssignedTo { get; set; }
    public int Priority { get; set; }
    public string? ReviewNotes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
}
