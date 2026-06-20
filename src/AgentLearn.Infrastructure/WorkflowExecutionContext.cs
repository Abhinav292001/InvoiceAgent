namespace AgentLearn.Infrastructure;

public interface IWorkflowExecutionContext
{
    Guid? WorkflowRunId { get; set; }
}

public sealed class WorkflowExecutionContext : IWorkflowExecutionContext
{
    public Guid? WorkflowRunId { get; set; }
}
