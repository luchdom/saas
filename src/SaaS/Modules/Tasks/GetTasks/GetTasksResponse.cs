namespace SaaS.Modules.Tasks.GetTasks;

public sealed record GetTasksResponse(
    Guid Id,
    Guid TenantId,
    string Title,
    string? Description,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static IReadOnlyList<GetTasksResponse> FromItems(IReadOnlyList<TaskItem> items)
    {
        return items.Select(item => new GetTasksResponse(
            item.Id,
            item.TenantId,
            item.Title,
            item.Description,
            item.Status.ToString(),
            item.CreatedAtUtc,
            item.UpdatedAtUtc)).ToList();
    }
}
