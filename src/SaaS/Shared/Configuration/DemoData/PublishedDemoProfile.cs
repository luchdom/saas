namespace SaaS.Shared.Configuration.DemoData;

public sealed record PublishedDemoProfile(
    string UserId,
    string Email,
    string DisplayName,
    string PlatformRole,
    string Status,
    bool ShowInLoginSelector,
    int? SelectorOrder);
