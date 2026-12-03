namespace SaaS.Modules.Tasks;

public sealed record TaskItem(
    Guid Id,
    Guid TenantId,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
