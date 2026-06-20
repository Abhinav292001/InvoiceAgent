using AgentLearn.Application.Governance;
using AgentLearn.Application.Persistence;
using AgentLearn.Application.Workflows;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using AgentLearn.Infrastructure;
using AgentLearn.Infrastructure.Agent;
using AgentLearn.Infrastructure.Governance;
using AgentLearn.Infrastructure.Persistence;
using AgentLearn.Infrastructure.Scenarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace AgentLearn.Application.Tests;

public sealed class PaymentInvestigationWorkflowTests
{
    [Theory]
    [InlineData("S1", MatchDecisionType.AutoMatch, WorkflowRunStatus.Posted, 90, 7)]
    [InlineData("S2", MatchDecisionType.PartialPayment, WorkflowRunStatus.Posted, 80, 7)]
    [InlineData("S3", MatchDecisionType.DuplicatePayment, WorkflowRunStatus.Escalated, 90, 7)]
    [InlineData("S4", MatchDecisionType.LikelyMatch, WorkflowRunStatus.Escalated, 70, 7)]
    [InlineData("S5", MatchDecisionType.Escalate, WorkflowRunStatus.Escalated, 40, 7)]
    [InlineData("S6", MatchDecisionType.FxMatch, WorkflowRunStatus.Escalated, 80, 7)]
    public async Task RunAsync_ScenarioProducesExpectedDecision(
        string scenarioId,
        MatchDecisionType expectedDecision,
        WorkflowRunStatus expectedStatus,
        int minConfidence,
        int minToolAudits)
    {
        await using var provider = BuildServices().BuildServiceProvider();
        using var scope = provider.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AgentLearnDbContext>();
        await db.Database.EnsureCreatedAsync();

        var payment = await SeedPaymentAsync(scope.ServiceProvider, scenarioId);
        var workflow = scope.ServiceProvider.GetRequiredService<IPaymentInvestigationWorkflow>();

        var run = await workflow.RunAsync(payment.Id);

        Assert.Equal(expectedDecision, run.Decision);
        Assert.True(run.Confidence >= minConfidence);
        Assert.Equal(expectedStatus, run.Status);
        Assert.False(string.IsNullOrWhiteSpace(run.DecisionJson));

        var steps = await db.AgentSteps.Where(s => s.WorkflowRunId == run.Id).ToListAsync();
        Assert.True(steps.Count >= 9);
        Assert.Contains(steps, s => s.Action == "Payment received");
        Assert.Contains(steps, s => s.Action == "Calculating allocations");
        Assert.Contains(steps, s => s.Action == "Decision generated");
        Assert.Contains(steps, s => s.Action == "Audit record created");

        var audits = await db.ToolCallAudits.Where(a => a.WorkflowRunId == run.Id).ToListAsync();
        Assert.True(audits.Count >= minToolAudits);
        Assert.Contains(audits, a => a.ToolName == "InvoiceTool");
        Assert.Contains(audits, a => a.ToolName == "EmailTool");

        if (expectedStatus == WorkflowRunStatus.Escalated)
        {
            var summary = await db.AnalystSummaries.FirstOrDefaultAsync(s => s.WorkflowRunId == run.Id);
            Assert.NotNull(summary);
            Assert.False(string.IsNullOrWhiteSpace(summary.Summary));

            var review = await db.ReviewQueueItems.FirstOrDefaultAsync(r => r.WorkflowRunId == run.Id);
            Assert.NotNull(review);
        }

        if (expectedStatus == WorkflowRunStatus.Posted)
        {
            var erpPosts = await db.PaymentApplications.Where(p => p.WorkflowRunId == run.Id).ToListAsync();
            Assert.NotEmpty(erpPosts);
        }
    }

    [Fact]
    public void AnalystSummaryGenerator_DuplicatePayment_HasHighRisk()
    {
        var generator = new AnalystSummaryGenerator(null!);
        var context = new InvestigationContext
        {
            WorkflowRunId = Guid.NewGuid(),
            Payment = new IncomingPayment
            {
                ScenarioId = "S3",
                PaymentReference = "PAY-DUP",
                Amount = 5000,
                Currency = "USD",
                SenderName = "Acme Corp"
            },
            ScenarioId = "S3",
            OpenInvoices = []
        };

        var decision = new AgentDecision
        {
            Decision = MatchDecisionType.DuplicatePayment,
            Confidence = 92,
            Reason = "Invoice already closed",
            RecommendedAction = "Escalate",
            Evidence = ["Invoice INV-2001 status: Closed"]
        };

        var summary = generator.Generate(context, decision);
        Assert.Equal(RiskLevel.High, summary.RiskLevel);
        Assert.Contains("duplicate", summary.Summary, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AnalystSummaryGenerator_HierarchyMatch_HasMediumRisk()
    {
        var generator = new AnalystSummaryGenerator(null!);
        var context = new InvestigationContext
        {
            WorkflowRunId = Guid.NewGuid(),
            Payment = new IncomingPayment
            {
                ScenarioId = "S4",
                PaymentReference = "PAY-S4",
                Amount = 12000,
                Currency = "USD",
                SenderName = "ACME HOLDINGS LLC"
            },
            ScenarioId = "S4",
            Customer = new CustomerProfile { PayerId = "acme", LegalName = "Acme Corp" },
            Hierarchy = new CustomerHierarchy
            {
                ParentCompany = "Acme Corp",
                Subsidiaries = ["ACME HOLDINGS LLC"]
            }
        };

        var decision = new AgentDecision
        {
            Decision = MatchDecisionType.LikelyMatch,
            Confidence = 82,
            Reason = "Hierarchy match",
            RecommendedAction = "Escalate for confirmation",
            Evidence = ["Hierarchy link found"]
        };

        var summary = generator.Generate(context, decision);
        Assert.Equal(RiskLevel.Medium, summary.RiskLevel);
        Assert.Contains("ACME HOLDINGS", summary.Summary);
    }

    [Fact]
    public void DecisionRuleValidator_FailsWhenAllocationsDoNotSumToTotal()
    {
        var context = new ReconciliationContext
        {
            WorkflowRunId = Guid.NewGuid(),
            OpenInvoices =
            [
                new Invoice
                {
                    InvoiceNumber = "INV-1001",
                    PayerId = "acme",
                    PayerName = "Acme Corp",
                    OpenBalance = 1200m,
                    Currency = "USD"
                }
            ]
        };

        var remittance = new RemittanceAdvice
        {
            PayerName = "Acme Corp",
            PaymentReference = "REM-1",
            TotalAmount = 2000m,
            Currency = "USD"
        };

        var allocations = new List<MatchAllocation>
        {
            new() { InvoiceNumber = "INV-1001", Amount = 500m }
        };

        var score = DecisionRuleValidator.ComputeRuleScore(
            context,
            remittance,
            allocations,
            new Application.Options.AgentOptions());

        Assert.True(score < 70);
    }

    private static async Task<IncomingPayment> SeedPaymentAsync(IServiceProvider services, string scenarioId)
    {
        var provider = services.GetRequiredService<IScenarioProvider>();
        var paymentRepo = services.GetRequiredService<IPaymentRepository>();
        var scenario = provider.GetByScenarioId(scenarioId)
            ?? throw new InvalidOperationException($"Scenario {scenarioId} not found.");
        var payment = provider.ToIncomingPayment(scenario);
        await paymentRepo.SeedFromScenariosAsync([payment]);
        return payment;
    }

    private static ServiceCollection BuildServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();

        var config = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = $"Data Source=investigation-test-{Guid.NewGuid()}.db",
            ["OpenAI:ApiKey"] = ""
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(config)
            .Build();

        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment());
        services.AddInfrastructure(configuration);
        services.Configure<Application.Options.AgentOptions>(configuration.GetSection(Application.Options.AgentOptions.SectionName));

        return services;
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "AgentLearn.Tests";
        public string ContentRootPath { get; set; } = FindSamplesRoot();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

        private static string FindSamplesRoot()
        {
            var dir = AppContext.BaseDirectory;
            while (dir is not null)
            {
                var candidate = Path.Combine(dir, "samples");
                if (Directory.Exists(candidate))
                    return dir;

                dir = Directory.GetParent(dir)?.FullName;
            }

            throw new InvalidOperationException("Could not locate samples directory.");
        }
    }
}
