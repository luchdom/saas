namespace SaaS.Modules.Tasks.Data.DemoData;

public sealed record PublishedDemoTask(
    Guid Id,
    Guid TenantId,
    string Title,
    string? Description,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
