namespace AgentLearn.Application.Options;

public sealed class AgentOptions
{
    public const string SectionName = "Agent";

    public int AutoPostConfidenceThreshold { get; set; } = 90;
    public decimal AmountTolerance { get; set; } = 0.01m;
}
