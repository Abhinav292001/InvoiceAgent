using AgentLearn.Application.Agent;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;

namespace AgentLearn.Infrastructure.Agent;

public sealed class GeminiOrchestrationState
{
    public required Guid WorkflowRunId { get; init; }
    public required IncomingPayment Payment { get; init; }
    public required string ScenarioId { get; init; }
    public CancellationToken CancellationToken { get; init; }

    public AgentDecision? Decision { get; set; }
    public bool PaymentApplied { get; set; }
    public string? ErpDocumentId { get; set; }
    public bool Escalated { get; set; }

    public List<Invoice> OpenInvoices { get; } = [];
    public List<Invoice> InvoiceHistory { get; } = [];
    public List<Invoice> DisputedInvoices { get; } = [];
    public EmailSearchResult? RemittanceEmail { get; set; }
    public EmailSearchResult? DisputeEmail { get; set; }
    public List<EmailSearchResult> Correspondence { get; } = [];
    public CustomerProfile? Customer { get; set; }
    public CustomerHierarchy? Hierarchy { get; set; }
    public CreditStatus? Credit { get; set; }
    public PaymentBehavior? PaymentBehavior { get; set; }
    public decimal? FxRate { get; set; }
    public bool DuplicateDetected { get; set; }

    public InvestigationContext ToContext() => new()
    {
        WorkflowRunId = WorkflowRunId,
        Payment = Payment,
        ScenarioId = ScenarioId,
        OpenInvoices = OpenInvoices,
        InvoiceHistory = InvoiceHistory,
        DisputedInvoices = DisputedInvoices,
        RemittanceEmail = RemittanceEmail,
        DisputeEmail = DisputeEmail,
        Correspondence = Correspondence,
        Customer = Customer,
        Hierarchy = Hierarchy,
        Credit = Credit,
        PaymentBehavior = PaymentBehavior,
        FxRate = FxRate,
        DuplicateDetected = DuplicateDetected
    };

    public GeminiOrchestrationResult ToResult() =>
        new()
        {
            Decision = Decision ?? new AgentDecision
            {
                Decision = MatchDecisionType.ReviewRequired,
                Confidence = 0,
                Reason = "Gemini did not finalize a decision.",
                RecommendedAction = "Manual review required",
                Evidence = []
            },
            Context = ToContext(),
            PaymentApplied = PaymentApplied,
            ErpDocumentId = ErpDocumentId,
            Escalated = Escalated
        };
}
