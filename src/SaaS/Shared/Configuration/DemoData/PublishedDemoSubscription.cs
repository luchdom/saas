namespace SaaS.Shared.Configuration.DemoData;

public sealed record PublishedDemoSubscription(
    Guid Id,
    Guid TenantId,
    string Provider,
    string PlanCode,
    string Status,
    DateTime CurrentPeriodStartUtc,
    DateTime CurrentPeriodEndUtc,
    bool CancelAtPeriodEnd,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
