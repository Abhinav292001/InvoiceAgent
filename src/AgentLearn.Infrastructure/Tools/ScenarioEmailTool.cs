using AgentLearn.Application.Governance;
using AgentLearn.Application.Tools;
using AgentLearn.Domain.Entities;
using AgentLearn.Infrastructure.Governance;
using AgentLearn.Infrastructure.Scenarios;

namespace AgentLearn.Infrastructure.Tools;

public sealed class ScenarioEmailTool(
    IScenarioContext scenarioContext,
    IToolAuditLogger auditLogger,
    IWorkflowExecutionContext workflowContext) : IEmailTool
{
    public Task<EmailSearchResult?> SearchRemittanceAdviceAsync(string payer, string? paymentReference, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "EmailTool", nameof(SearchRemittanceAdviceAsync),
            new { payer, paymentReference }, "Invoice references located", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                if (string.IsNullOrWhiteSpace(scenario.Remittance))
                    return Task.FromResult<EmailSearchResult?>(null);

                return Task.FromResult<EmailSearchResult?>(new EmailSearchResult
                {
                    Subject = $"Payment Advice - {scenario.Payment.Reference}",
                    Body = scenario.Remittance,
                    ReceivedAt = DateTimeOffset.UtcNow.AddDays(-1)
                });
            }, cancellationToken);

    public Task<EmailSearchResult?> SearchDisputeEmailsAsync(string payer, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "EmailTool", nameof(SearchDisputeEmailsAsync),
            new { payer }, "Search dispute correspondence", () =>
            {
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                if (string.IsNullOrWhiteSpace(scenario.DisputeEmail))
                    return Task.FromResult<EmailSearchResult?>(null);

                var lines = scenario.DisputeEmail.Split('\n');
                return Task.FromResult<EmailSearchResult?>(new EmailSearchResult
                {
                    Subject = lines.FirstOrDefault(l => l.StartsWith("Subject:", StringComparison.OrdinalIgnoreCase))
                        ?.Replace("Subject:", "", StringComparison.OrdinalIgnoreCase).Trim() ?? "Dispute",
                    Body = scenario.DisputeEmail,
                    ReceivedAt = DateTimeOffset.UtcNow.AddDays(-3)
                });
            }, cancellationToken);

    public Task<IReadOnlyList<EmailSearchResult>> SearchCustomerCorrespondenceAsync(string payer, string? subjectHint, CancellationToken cancellationToken = default) =>
        ToolAuditHelper.AuditAsync(auditLogger, workflowContext, "EmailTool", nameof(SearchCustomerCorrespondenceAsync),
            new { payer, subjectHint }, "Search customer correspondence", () =>
            {
                var results = new List<EmailSearchResult>();
                var scenario = scenarioContext.Current ?? throw new InvalidOperationException("No scenario loaded.");
                if (!string.IsNullOrWhiteSpace(scenario.Remittance))
                    results.Add(new EmailSearchResult { Subject = "Remittance", Body = scenario.Remittance, ReceivedAt = DateTimeOffset.UtcNow });
                if (!string.IsNullOrWhiteSpace(scenario.DisputeEmail))
                    results.Add(new EmailSearchResult { Subject = "Dispute", Body = scenario.DisputeEmail, ReceivedAt = DateTimeOffset.UtcNow });
                return Task.FromResult<IReadOnlyList<EmailSearchResult>>(results);
            }, cancellationToken);
}
