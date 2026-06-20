using AgentLearn.Application.Governance;
using AgentLearn.Application.Tools;
using AgentLearn.Domain.Entities;
using AgentLearn.Infrastructure.Governance;
using AgentLearn.Infrastructure.Scenarios;

namespace AgentLearn.Infrastructure.Tools;

public sealed class ScenarioCustomerTool(
    IScenarioContext scenarioContext,
    IToolAuditLogger auditLogger,
    IWorkflowExecutionContext workflowContext) : ICustomerTool
{
    public Task<CustomerProfile?> GetCustomerProfileAsync(string payerId, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "CustomerTool", nameof(GetCustomerProfileAsync),
            new { payerId }, "Customer profile lookup", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                if (!scenario.Customer.PayerId.Equals(payerId, StringComparison.OrdinalIgnoreCase))
                    return Task.FromResult<CustomerProfile?>(null);
                return Task.FromResult<CustomerProfile?>(ScenarioMapper.ToCustomer(scenario.Customer));
            }, cancellationToken);

    public Task<CustomerProfile?> ResolveCustomerByNameAsync(string payerName, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "CustomerTool", nameof(ResolveCustomerByNameAsync),
            new { payerName }, "Resolve customer by name", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                var c = scenario.Customer;
                if (c.LegalName.Contains(payerName, StringComparison.OrdinalIgnoreCase) ||
                    payerName.Contains(c.LegalName, StringComparison.OrdinalIgnoreCase) ||
                    c.Aliases.Any(a => payerName.Contains(a, StringComparison.OrdinalIgnoreCase)))
                    return Task.FromResult<CustomerProfile?>(ScenarioMapper.ToCustomer(c));

                if (scenario.Hierarchy?.ParentCompany.Contains(payerName, StringComparison.OrdinalIgnoreCase) == true)
                    return Task.FromResult<CustomerProfile?>(ScenarioMapper.ToCustomer(c));

                return Task.FromResult<CustomerProfile?>(null);
            }, cancellationToken);

    public Task<CustomerHierarchy?> GetCustomerHierarchyAsync(string customerId, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "CustomerTool", nameof(GetCustomerHierarchyAsync),
            new { customerId }, "Customer hierarchy lookup", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                if (scenario.Hierarchy is null)
                    return Task.FromResult<CustomerHierarchy?>(null);

                return Task.FromResult<CustomerHierarchy?>(new CustomerHierarchy
                {
                    ParentCompany = scenario.Hierarchy.ParentCompany,
                    Subsidiaries = scenario.Hierarchy.Subsidiaries
                });
            }, cancellationToken);

    public Task<CreditStatus?> GetCreditStatusAsync(string customerId, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "CustomerTool", nameof(GetCreditStatusAsync),
            new { customerId }, "Credit status lookup", () =>
                Task.FromResult<CreditStatus?>(new CreditStatus
                {
                    Rating = "A",
                    CreditLimit = 500000,
                    AvailableCredit = 350000
                }), cancellationToken);

    public Task<PaymentBehavior?> GetPaymentBehaviorAsync(string customerId, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "CustomerTool", nameof(GetPaymentBehaviorAsync),
            new { customerId }, "Historical payment behavior", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                if (scenario.PaymentBehavior is null)
                    return Task.FromResult<PaymentBehavior?>(new PaymentBehavior
                    {
                        AverageDaysToPay = 30,
                        PartialPaymentCount = 0,
                        Notes = ["Standard payment terms"]
                    });

                return Task.FromResult<PaymentBehavior?>(new PaymentBehavior
                {
                    AverageDaysToPay = scenario.PaymentBehavior.AverageDaysToPay,
                    PartialPaymentCount = scenario.PaymentBehavior.PartialPaymentCount,
                    Notes = scenario.PaymentBehavior.Notes
                });
            }, cancellationToken);
}
