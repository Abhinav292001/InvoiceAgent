using AgentLearn.Application.Persistence;
using AgentLearn.Application.Workflows;
using AgentLearn.Domain.Entities;
using MediatR;

namespace AgentLearn.Application.Commands;

public sealed record RunReconciliationCommand(ReconciliationRequest Request) : IRequest<WorkflowRun>;

public sealed class RunReconciliationHandler(
    IPaymentRepository paymentRepository,
    IPaymentInvestigationWorkflow workflow)
    : IRequestHandler<RunReconciliationCommand, WorkflowRun>
{
    public async Task<WorkflowRun> Handle(RunReconciliationCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var payments = await paymentRepository.GetAllAsync(cancellationToken);
        var payment = payments.FirstOrDefault(p =>
            (!string.IsNullOrWhiteSpace(request.PayerId) && p.PayerId == request.PayerId) ||
            (!string.IsNullOrWhiteSpace(request.PaymentReference) && p.PaymentReference == request.PaymentReference))
            ?? throw new InvalidOperationException("No matching payment in queue.");

        return await workflow.RunAsync(payment.Id, cancellationToken: cancellationToken);
    }
}
