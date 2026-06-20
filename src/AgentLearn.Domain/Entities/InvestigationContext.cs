namespace AgentLearn.Domain.Entities;

public sealed class InvestigationContext
{
    public required Guid WorkflowRunId { get; init; }
    public required IncomingPayment Payment { get; init; }
    public required string ScenarioId { get; init; }
    public IReadOnlyList<Invoice> OpenInvoices { get; set; } = [];
    public IReadOnlyList<Invoice> InvoiceHistory { get; set; } = [];
    public IReadOnlyList<Invoice> DisputedInvoices { get; set; } = [];
    public EmailSearchResult? RemittanceEmail { get; set; }
    public EmailSearchResult? DisputeEmail { get; set; }
    public IReadOnlyList<EmailSearchResult> Correspondence { get; set; } = [];
    public CustomerProfile? Customer { get; set; }
    public CustomerHierarchy? Hierarchy { get; set; }
    public CreditStatus? Credit { get; set; }
    public PaymentBehavior? PaymentBehavior { get; set; }
    public RemittanceAdvice? ParsedRemittance { get; set; }
    public decimal? FxRate { get; set; }
    public bool DuplicateDetected { get; set; }
}

public sealed class CustomerHierarchy
{
    public required string ParentCompany { get; init; }
    public IReadOnlyList<string> Subsidiaries { get; init; } = [];
}

public sealed class CreditStatus
{
    public required string Rating { get; init; }
    public decimal CreditLimit { get; init; }
    public decimal AvailableCredit { get; init; }
}

public sealed class PaymentBehavior
{
    public int AverageDaysToPay { get; init; }
    public int PartialPaymentCount { get; init; }
    public IReadOnlyList<string> Notes { get; init; } = [];
}
