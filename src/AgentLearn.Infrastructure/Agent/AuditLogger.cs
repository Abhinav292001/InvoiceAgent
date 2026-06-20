using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using AgentLearn.Application.Agent;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using AgentLearn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgentLearn.Infrastructure.Agent;

public interface IAuditStepBroadcaster
{
    ChannelReader<AgentStep> Subscribe(Guid workflowRunId);
    void Publish(AgentStep step);
}

public sealed class AuditStepBroadcaster : IAuditStepBroadcaster
{
    private readonly ConcurrentDictionary<Guid, Channel<AgentStep>> _channels = new();

    public ChannelReader<AgentStep> Subscribe(Guid workflowRunId)
    {
        var channel = _channels.GetOrAdd(workflowRunId, _ => Channel.CreateUnbounded<AgentStep>());
        return channel.Reader;
    }

    public void Publish(AgentStep step)
    {
        if (_channels.TryGetValue(step.WorkflowRunId, out var channel))
        {
            channel.Writer.TryWrite(step);
        }
    }
}

public sealed class AuditLogger(
    AgentLearnDbContext dbContext,
    IAuditStepBroadcaster broadcaster) : IAuditLogger
{
    public async Task LogAsync(
        Guid workflowRunId,
        string action,
        string source,
        StepType stepType,
        object? detail = null,
        CancellationToken cancellationToken = default)
    {
        var step = new AgentStep
        {
            WorkflowRunId = workflowRunId,
            Timestamp = DateTimeOffset.UtcNow,
            Action = action,
            Source = source,
            StepType = stepType,
            DetailJson = detail is null ? null : JsonSerializer.Serialize(detail)
        };

        dbContext.AgentSteps.Add(new AgentStepEntity
        {
            Id = step.Id,
            WorkflowRunId = step.WorkflowRunId,
            Timestamp = step.Timestamp,
            Action = step.Action,
            Source = step.Source,
            StepType = step.StepType,
            DetailJson = step.DetailJson
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        broadcaster.Publish(step);
    }

    public async Task<IReadOnlyList<AgentStep>> GetStepsAsync(Guid workflowRunId, CancellationToken cancellationToken = default)
    {
        var steps = await dbContext.AgentSteps.AsNoTracking()
            .Where(s => s.WorkflowRunId == workflowRunId)
            .ToListAsync(cancellationToken);

        return steps
            .OrderBy(s => s.Timestamp)
            .Select(s => new AgentStep
            {
                Id = s.Id,
                WorkflowRunId = s.WorkflowRunId,
                Timestamp = s.Timestamp,
                Action = s.Action,
                Source = s.Source,
                StepType = s.StepType,
                DetailJson = s.DetailJson
            })
            .ToList();
    }
}
