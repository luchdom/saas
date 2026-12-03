namespace SaaS.Shared.Configuration.DemoData;

public sealed record PublishedDemoMembership(
    Guid Id,
    Guid TenantId,
    string UserId,
    string Role,
    DateTime CreatedAtUtc);
