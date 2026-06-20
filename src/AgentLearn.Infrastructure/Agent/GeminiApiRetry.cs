using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace AgentLearn.Infrastructure.Agent;

internal static class GeminiApiRetry
{
    public static bool IsTransientFailure(Exception ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (current is HttpOperationException httpEx &&
                (httpEx.StatusCode == System.Net.HttpStatusCode.TooManyRequests ||
                 httpEx.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable))
            {
                return true;
            }

            if (current.Message.Contains("429", StringComparison.Ordinal) ||
                current.Message.Contains("Too Many Requests", StringComparison.OrdinalIgnoreCase) ||
                current.Message.Contains("503", StringComparison.Ordinal) ||
                current.Message.Contains("Resource exhausted", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static async Task<T> ExecuteAsync<T>(
        Func<Task<T>> action,
        int maxRetries,
        int initialDelaySeconds,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await action();
            }
            catch (Exception ex) when (IsTransientFailure(ex) && attempt < maxRetries)
            {
                var delaySeconds = initialDelaySeconds * Math.Pow(2, attempt);
                logger.LogWarning(
                    ex,
                    "Gemini transient error (attempt {Attempt}/{MaxRetries}); retrying in {Delay:F0}s",
                    attempt + 1,
                    maxRetries,
                    delaySeconds);

                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken);
            }
        }
    }

    public static Task ExecuteAsync(
        Func<Task> action,
        int maxRetries,
        int initialDelaySeconds,
        ILogger logger,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            async () =>
            {
                await action();
                return true;
            },
            maxRetries,
            initialDelaySeconds,
            logger,
            cancellationToken);
}
