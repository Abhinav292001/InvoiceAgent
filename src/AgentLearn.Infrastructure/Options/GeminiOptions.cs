namespace AgentLearn.Infrastructure.Options;

public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";

    public string? ApiKey { get; set; }
    public string ModelId { get; set; } = "gemini-2.0-flash";
    public bool Enabled { get; set; } = true;

    /// <summary>Retry Gemini API calls on 429/503.</summary>
    public int MaxRetries { get; set; } = 4;

    /// <summary>Base delay in seconds; doubles each retry (2, 4, 8…).</summary>
    public int InitialRetryDelaySeconds { get; set; } = 2;

    /// <summary>Pause between tool invocations to reduce burst rate on free tier.</summary>
    public int InterToolDelayMs { get; set; } = 400;

    /// <summary>When Gemini fails (e.g. rate limit), run the rule engine instead of failing the workflow.</summary>
    public bool FallbackToRulesOnFailure { get; set; } = true;
}
