using AgentLearn.Domain.Entities;
using FluentValidation;

namespace AgentLearn.Application.Validation;

public sealed class ReconciliationRequestValidator : AbstractValidator<ReconciliationRequest>
{
    public ReconciliationRequestValidator()
    {
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.PayerId) || !string.IsNullOrWhiteSpace(x.PaymentReference))
            .WithMessage("Either PayerId or PaymentReference must be provided.");
    }
}
