namespace SaaS.Modules.Tasks.CreateTask;

public sealed record CreateTaskRequest
{
    public string Title { get; init; } = string.Empty;

    public string? Description { get; init; }

    public override string ToString() => GetType().ToString();
}
