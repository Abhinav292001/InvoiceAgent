using AgentLearn.Application.Workflows;
using AgentLearn.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AgentLearn.Infrastructure.Workflows;

public sealed class WorkflowExecutor(
    IServiceScopeFactory scopeFactory,
    ILogger<WorkflowExecutor> logger) : IWorkflowExecutor
{
    public async Task<Guid> StartInvestigationAsync(Guid paymentId, CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var paymentRepo = scope.ServiceProvider.GetRequiredService<Application.Persistence.IPaymentRepository>();
        var workflowRepo = scope.ServiceProvider.GetRequiredService<Application.Persistence.IWorkflowRunRepository>();

        var payment = await paymentRepo.GetByIdAsync(paymentId, cancellationToken)
            ?? throw new InvalidOperationException("Payment not found.");

        var run = new Domain.Entities.WorkflowRun
        {
            StartedAt = DateTimeOffset.UtcNow,
            PaymentId = paymentId,
            PaymentReference = payment.PaymentReference,
            PayerId = payment.PayerId,
            ScenarioId = payment.ScenarioId,
            Status = WorkflowRunStatus.Running
        };
        await workflowRepo.CreateAsync(run, cancellationToken);
        var runId = run.Id;

        _ = Task.Run(async () =>
        {
            try
            {
                using var bgScope = scopeFactory.CreateScope();
                var workflow = bgScope.ServiceProvider.GetRequiredService<IPaymentInvestigationWorkflow>();
                await workflow.RunAsync(paymentId, runId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Background investigation failed for payment {PaymentId}", paymentId);
            }
        }, CancellationToken.None);

        return runId;
    }
}
