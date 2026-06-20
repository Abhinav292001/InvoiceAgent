using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Tools;

public interface ICustomerTool
{
    Task<CustomerProfile?> GetCustomerProfileAsync(string payerId, CancellationToken cancellationToken = default);
    Task<CustomerProfile?> ResolveCustomerByNameAsync(string payerName, CancellationToken cancellationToken = default);
    Task<CustomerHierarchy?> GetCustomerHierarchyAsync(string customerId, CancellationToken cancellationToken = default);
    Task<CreditStatus?> GetCreditStatusAsync(string customerId, CancellationToken cancellationToken = default);
    Task<PaymentBehavior?> GetPaymentBehaviorAsync(string customerId, CancellationToken cancellationToken = default);
}
