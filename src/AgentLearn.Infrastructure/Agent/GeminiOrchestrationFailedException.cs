namespace AgentLearn.Infrastructure.Agent;

public sealed class GeminiOrchestrationFailedException : Exception
{
    public GeminiOrchestrationFailedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public bool IsRateLimited { get; init; }
}
