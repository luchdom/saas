using System.Collections.Immutable;

namespace SaaS.Shared.Configuration.DemoData;

public sealed class PublishedDemoProfileCatalog(IPublishedDemoManifestLoader loader) : IPublishedDemoProfileCatalog
{
    private readonly Lazy<PublishedDemoManifest> manifest = new(loader.Load, LazyThreadSafetyMode.ExecutionAndPublication);
    private readonly Lazy<IReadOnlyList<PublishedDemoProfile>> loginSelectorProfiles = new(
        () => loader.Load().Profiles
            .Where(profile => profile.ShowInLoginSelector)
            .OrderBy(profile => profile.SelectorOrder)
            .ToImmutableArray(),
        LazyThreadSafetyMode.ExecutionAndPublication);

    public PublishedDemoManifest Manifest => manifest.Value;
    public IReadOnlyList<PublishedDemoProfile> Profiles => Manifest.Profiles;
    public IReadOnlyList<PublishedDemoProfile> LoginSelectorProfiles => loginSelectorProfiles.Value;

    public bool IsPublishedDemoUser(string? userId) =>
        userId is not null && Profiles.Any(profile => string.Equals(profile.UserId, userId, StringComparison.Ordinal));

    public bool CanAuthenticate(string? userId, bool demoModeEnabled) =>
        !IsPublishedDemoUser(userId) || demoModeEnabled;
}
