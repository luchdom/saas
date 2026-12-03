namespace SaaS.Modules.Tasks.CompleteTask;

public sealed record CompleteTaskRequest
{
    public Guid Id { get; init; }

    public override string ToString() => GetType().ToString();
}
