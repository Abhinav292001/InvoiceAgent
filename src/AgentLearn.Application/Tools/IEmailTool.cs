using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Tools;

public interface IEmailTool
{
    Task<EmailSearchResult?> SearchRemittanceAdviceAsync(string payer, string? paymentReference, CancellationToken cancellationToken = default);
    Task<EmailSearchResult?> SearchDisputeEmailsAsync(string payer, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EmailSearchResult>> SearchCustomerCorrespondenceAsync(string payer, string? subjectHint, CancellationToken cancellationToken = default);
}
