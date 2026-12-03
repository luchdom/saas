namespace SaaS.Modules.Tasks.CreateTask;

public sealed record CreateTaskResponse(
    Guid Id,
    Guid TenantId,
    string Title,
    string? Description,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static CreateTaskResponse FromItem(TaskItem item)
    {
        return new CreateTaskResponse(
            item.Id,
            item.TenantId,
            item.Title,
            item.Description,
            item.Status.ToString(),
            item.CreatedAtUtc,
            item.UpdatedAtUtc);
    }
}
