namespace SaaS.Modules.Tasks.Data.Entities;

public sealed class TaskItemEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Status { get; set; } = TaskItemStatus.Todo.ToString();

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
