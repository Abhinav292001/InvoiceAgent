using AgentLearn.Application;
using AgentLearn.Application.Agent;
using AgentLearn.Application.Governance;
using AgentLearn.Application.Persistence;
using AgentLearn.Application.Tools;
using AgentLearn.Application.Workflows;
using AgentLearn.Infrastructure.Agent;
using AgentLearn.Infrastructure.Governance;
using AgentLearn.Infrastructure.Persistence;
using AgentLearn.Infrastructure.Scenarios;
using AgentLearn.Infrastructure.Tools;
using AgentLearn.Infrastructure.Workflows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AgentLearn.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<Options.OpenAiOptions>(configuration.GetSection(Options.OpenAiOptions.SectionName));
        services.Configure<Options.GeminiOptions>(configuration.GetSection(Options.GeminiOptions.SectionName));

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=agentlearn.db";

        services.AddDbContext<AgentLearnDbContext>(options => options.UseSqlite(connectionString));

        services.AddSingleton<IScenarioProvider, MockScenarioProvider>();
        services.AddScoped<IScenarioContext, ScenarioContext>();
        services.AddScoped<IWorkflowExecutionContext, WorkflowExecutionContext>();

        services.AddSingleton<IAuditStepBroadcaster, AuditStepBroadcaster>();
        services.AddScoped<Application.Agent.IAuditLogger, AuditLogger>();
        services.AddScoped<IWorkflowRunRepository, WorkflowRunRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IToolAuditLogger, ToolAuditLogger>();
        services.AddScoped<IAnalystSummaryGenerator, AnalystSummaryGenerator>();
        services.AddScoped<IReviewQueueService, ReviewQueueService>();

        services.AddScoped<IInvoiceTool, ScenarioInvoiceTool>();
        services.AddScoped<IEmailTool, ScenarioEmailTool>();
        services.AddScoped<ICustomerTool, ScenarioCustomerTool>();
        services.AddScoped<IErpTool, ScenarioErpTool>();
        services.AddScoped<Application.Tools.IEscalationTool, EscalationToolImpl>();

        services.AddScoped<IInvestigationEngine, InvestigationEngine>();
        services.AddScoped<EnterpriseRuleDecisionEngine>();
        services.AddScoped<IEnterpriseDecisionEngine, EnterpriseRuleDecisionEngine>();
        services.AddScoped<IEnterpriseActionEngine, EnterpriseActionEngine>();

        services.AddScoped<ArAgentToolsPluginFactory>();
        services.AddScoped<GeminiKernelFactory>();
        services.AddScoped<IGeminiOrchestrator, GeminiOrchestrator>();
        services.AddScoped<IPaymentInvestigationWorkflow, PaymentInvestigationWorkflow>();
        services.AddScoped<IWorkflowExecutor, WorkflowExecutor>();

        services.AddHostedService<PaymentSeedService>();

        return services;
    }
}

public sealed class PaymentSeedService(
    IServiceProvider services,
    IHostApplicationLifetime lifetime) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        lifetime.ApplicationStarted.Register(() =>
        {
            _ = Task.Run(async () =>
            {
                using var scope = services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AgentLearnDbContext>();
                await db.Database.EnsureDeletedAsync();
                await db.Database.EnsureCreatedAsync();

                var provider = scope.ServiceProvider.GetRequiredService<IScenarioProvider>();
                var paymentRepo = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
                var payments = provider.GetAllScenarios()
                    .Select(s => provider.ToIncomingPayment(s))
                    .ToList();
                await paymentRepo.SeedFromScenariosAsync(payments, cancellationToken);
            }, cancellationToken);
        });
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
