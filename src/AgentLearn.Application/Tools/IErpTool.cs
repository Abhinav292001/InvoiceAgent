using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Tools;

public interface IErpTool
{
    Task<ErpPostResult> ApplyPaymentAsync(PaymentApplicationRequest request, CancellationToken cancellationToken = default);
    Task<ErpPostResult> CreateAllocationAsync(IReadOnlyList<MatchAllocation> allocations, Guid workflowRunId, CancellationToken cancellationToken = default);
    Task<string> CreateExceptionCaseAsync(string description, Guid workflowRunId, CancellationToken cancellationToken = default);
    Task<string> CreateEscalationTaskAsync(string description, Guid workflowRunId, CancellationToken cancellationToken = default);
    Task<bool> CheckDuplicatePaymentAsync(string invoiceNumber, string paymentReference, CancellationToken cancellationToken = default);
    Task<decimal?> GetFxRateAsync(string fromCurrency, string toCurrency, CancellationToken cancellationToken = default);
}
