namespace SaaS.Shared.Configuration.DemoData;

public interface IPublishedDemoProfileCatalog
{
    PublishedDemoManifest Manifest { get; }
    IReadOnlyList<PublishedDemoProfile> Profiles { get; }
    IReadOnlyList<PublishedDemoProfile> LoginSelectorProfiles { get; }
    bool IsPublishedDemoUser(string? userId);
    bool CanAuthenticate(string? userId, bool demoModeEnabled);
}
