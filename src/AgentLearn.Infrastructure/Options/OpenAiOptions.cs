namespace AgentLearn.Infrastructure.Options;

public sealed class OpenAiOptions
{
    public const string SectionName = "OpenAI";

    public string? ApiKey { get; set; }
    public string ModelId { get; set; } = "gpt-4o-mini";
}
