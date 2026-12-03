namespace SaaS.Modules.Tasks.CompleteTask;

public sealed record CompleteTaskResponse(
    Guid Id,
    Guid TenantId,
    string Title,
    string? Description,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static CompleteTaskResponse FromItem(TaskItem item)
    {
        return new CompleteTaskResponse(
            item.Id,
            item.TenantId,
            item.Title,
            item.Description,
            item.Status.ToString(),
            item.CreatedAtUtc,
            item.UpdatedAtUtc);
    }
}
