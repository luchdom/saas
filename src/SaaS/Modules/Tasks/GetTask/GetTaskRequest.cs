namespace SaaS.Modules.Tasks.GetTask;

public sealed record GetTaskRequest
{
    public Guid Id { get; init; }

    public override string ToString() => GetType().ToString();
}
