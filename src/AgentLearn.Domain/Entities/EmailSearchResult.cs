namespace AgentLearn.Domain.Entities;

public sealed class EmailSearchResult
{
    public required string Subject { get; init; }
    public required string Body { get; init; }
    public string? AttachmentText { get; init; }
    public DateTimeOffset ReceivedAt { get; init; }
}
