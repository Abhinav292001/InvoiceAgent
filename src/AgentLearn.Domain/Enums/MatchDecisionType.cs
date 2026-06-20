namespace AgentLearn.Domain.Enums;

public enum MatchDecisionType
{
    SingleInvoiceMatch,
    MultiInvoiceMatch,
    PartialMatch,
    NoMatch,
    ReviewRequired,
    AutoMatch,
    PartialPayment,
    DuplicatePayment,
    LikelyMatch,
    Escalate,
    FxMatch
}
