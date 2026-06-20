using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;

namespace AgentLearn.Infrastructure.Scenarios;

public sealed class ScenarioData
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string ExpectedDecision { get; set; } = "";
    public ScenarioPayment Payment { get; set; } = new();
    public List<ScenarioInvoice> Invoices { get; set; } = [];
    public string? Remittance { get; set; }
    public string? DisputeEmail { get; set; }
    public ScenarioCustomer Customer { get; set; } = new();
    public ScenarioHierarchy? Hierarchy { get; set; }
    public ScenarioPaymentBehavior? PaymentBehavior { get; set; }
    public decimal? FxRate { get; set; }
    public bool DuplicatePayment { get; set; }
}

public sealed class ScenarioPayment
{
    public string SenderName { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Reference { get; set; } = "";
    public string? PayerId { get; set; }
}

public sealed class ScenarioInvoice
{
    public string InvoiceNumber { get; set; } = "";
    public string PayerId { get; set; } = "";
    public string PayerName { get; set; } = "";
    public decimal OpenBalance { get; set; }
    public string Currency { get; set; } = "USD";
    public string DueDate { get; set; } = "";
    public string Status { get; set; } = "Open";
}

public sealed class ScenarioCustomer
{
    public string PayerId { get; set; } = "";
    public string LegalName { get; set; } = "";
    public List<string> Aliases { get; set; } = [];
    public string? AccountNumber { get; set; }
}

public sealed class ScenarioHierarchy
{
    public string ParentCompany { get; set; } = "";
    public List<string> Subsidiaries { get; set; } = [];
}

public sealed class ScenarioPaymentBehavior
{
    public int AverageDaysToPay { get; set; }
    public int PartialPaymentCount { get; set; }
    public List<string> Notes { get; set; } = [];
}

public interface IScenarioContext
{
    ScenarioData? Current { get; }
    void SetScenario(ScenarioData scenario);
    void Clear();
}

public sealed class ScenarioContext : IScenarioContext
{
    public ScenarioData? Current { get; private set; }
    public void SetScenario(ScenarioData scenario) => Current = scenario;
    public void Clear() => Current = null;
}

public interface IScenarioProvider
{
    IReadOnlyList<ScenarioData> GetAllScenarios();
    ScenarioData? GetByScenarioId(string scenarioId);
    ScenarioData? GetByPaymentReference(string reference);
    IncomingPayment ToIncomingPayment(ScenarioData scenario);
}

public sealed class MockScenarioProvider : IScenarioProvider
{
    private readonly Lazy<IReadOnlyList<ScenarioData>> _scenarios;

    public MockScenarioProvider()
    {
        _scenarios = new Lazy<IReadOnlyList<ScenarioData>>(LoadAll);
    }

    public IReadOnlyList<ScenarioData> GetAllScenarios() => _scenarios.Value;

    public ScenarioData? GetByScenarioId(string scenarioId) =>
        _scenarios.Value.FirstOrDefault(s => s.Id.Equals(scenarioId, StringComparison.OrdinalIgnoreCase));

    public ScenarioData? GetByPaymentReference(string reference) =>
        _scenarios.Value.FirstOrDefault(s =>
            s.Payment.Reference.Equals(reference, StringComparison.OrdinalIgnoreCase));

    public IncomingPayment ToIncomingPayment(ScenarioData scenario) => new()
    {
        Id = Guid.NewGuid(),
        ScenarioId = scenario.Id,
        SenderName = scenario.Payment.SenderName,
        Amount = scenario.Payment.Amount,
        Currency = scenario.Payment.Currency,
        PaymentReference = scenario.Payment.Reference,
        PayerId = scenario.Payment.PayerId,
        Status = PaymentStatus.Pending,
        ReceivedAt = DateTimeOffset.UtcNow
    };

    private static IReadOnlyList<ScenarioData> LoadAll()
    {
        var ids = new[] { "S1", "S2", "S3", "S4", "S5", "S6" };
        var list = new List<ScenarioData>();
        foreach (var id in ids)
        {
            var path = SampleDataPaths.Resolve($"scenarios/{id}/scenario.json");
            var json = File.ReadAllText(path);
            var scenario = System.Text.Json.JsonSerializer.Deserialize<ScenarioData>(json,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (scenario is not null)
                list.Add(scenario);
        }
        return list;
    }
}

public static class ScenarioMapper
{
    public static Invoice ToInvoice(ScenarioInvoice i) => new()
    {
        InvoiceNumber = i.InvoiceNumber,
        PayerId = i.PayerId,
        PayerName = i.PayerName,
        OpenBalance = i.OpenBalance,
        Currency = i.Currency,
        DueDate = DateOnly.Parse(i.DueDate),
        Status = Enum.Parse<InvoiceStatus>(i.Status, ignoreCase: true)
    };

    public static CustomerProfile ToCustomer(ScenarioCustomer c) => new()
    {
        PayerId = c.PayerId,
        LegalName = c.LegalName,
        Aliases = c.Aliases,
        AccountNumber = c.AccountNumber
    };
}
