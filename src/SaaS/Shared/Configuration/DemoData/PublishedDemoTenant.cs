namespace SaaS.Shared.Configuration.DemoData;

public sealed record PublishedDemoTenant(
    Guid Id,
    string Name,
    string Slug,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
