namespace SaaS.Modules.Tasks.GetTask;

public sealed record GetTaskResponse(
    Guid Id,
    Guid TenantId,
    string Title,
    string? Description,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static GetTaskResponse FromItem(TaskItem item)
    {
        return new GetTaskResponse(
            item.Id,
            item.TenantId,
            item.Title,
            item.Description,
            item.Status.ToString(),
            item.CreatedAtUtc,
            item.UpdatedAtUtc);
    }
}
