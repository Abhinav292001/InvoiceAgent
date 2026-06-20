using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Agent;

public interface IGeminiOrchestrator
{
    bool IsEnabled { get; }
    Task<GeminiOrchestrationResult> InvestigateAsync(
        Guid workflowRunId,
        IncomingPayment payment,
        CancellationToken cancellationToken = default);
}

public sealed class GeminiOrchestrationResult
{
    public required AgentDecision Decision { get; init; }
    public required InvestigationContext Context { get; init; }
    public bool PaymentApplied { get; init; }
    public string? ErpDocumentId { get; init; }
    public bool Escalated { get; init; }
}
