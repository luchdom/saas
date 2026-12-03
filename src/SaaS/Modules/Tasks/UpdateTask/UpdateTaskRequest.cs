namespace SaaS.Modules.Tasks.UpdateTask;

public sealed record UpdateTaskRequest
{
    public Guid Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? Description { get; init; }

    public override string ToString() => GetType().ToString();
}
