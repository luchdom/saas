namespace SaaS.Modules.Tasks.UpdateTask;

public sealed record UpdateTaskResponse(
    Guid Id,
    Guid TenantId,
    string Title,
    string? Description,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static UpdateTaskResponse FromItem(TaskItem item)
    {
        return new UpdateTaskResponse(
            item.Id,
            item.TenantId,
            item.Title,
            item.Description,
            item.Status.ToString(),
            item.CreatedAtUtc,
            item.UpdatedAtUtc);
    }
}
