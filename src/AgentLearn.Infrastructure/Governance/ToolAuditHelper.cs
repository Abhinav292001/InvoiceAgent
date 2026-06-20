using System.Diagnostics;
using System.Text.Json;
using AgentLearn.Application.Governance;

namespace AgentLearn.Infrastructure.Governance;

public static class ToolAuditHelper
{
    public static async Task<T> AuditAsync<T>(
        IToolAuditLogger logger,
        IWorkflowExecutionContext ctx,
        string toolName,
        string method,
        object input,
        string reason,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        if (ctx.WorkflowRunId is null)
            return await action();

        var sw = Stopwatch.StartNew();
        var result = await action();
        sw.Stop();

        await logger.LogToolCallAsync(
            ctx.WorkflowRunId.Value,
            toolName,
            method,
            input,
            result ?? (object)"null",
            reason,
            sw.ElapsedMilliseconds,
            cancellationToken);

        return result;
    }
}
