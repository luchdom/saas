using System.Collections.Immutable;

namespace SaaS.Shared.Configuration.DemoData;

/// <summary>
/// Validated, immutable input for the published demo. Module seeders map these records to their own persistence types.
/// </summary>
public sealed class PublishedDemoManifest
{
    public const string SchemaVersion = "1";

    public PublishedDemoManifest(
        IReadOnlyCollection<PublishedDemoPlatformRole> platformRoles,
        IReadOnlyCollection<PublishedDemoProfile> profiles,
        IReadOnlyCollection<PublishedDemoTenant> tenants,
        IReadOnlyCollection<PublishedDemoMembership> memberships,
        IReadOnlyCollection<PublishedDemoSubscription> subscriptions)
    {
        PlatformRoles = platformRoles.ToImmutableArray();
        Profiles = profiles.ToImmutableArray();
        Tenants = tenants.ToImmutableArray();
        Memberships = memberships.ToImmutableArray();
        Subscriptions = subscriptions.ToImmutableArray();
    }

    public IReadOnlyList<PublishedDemoPlatformRole> PlatformRoles { get; }
    public IReadOnlyList<PublishedDemoProfile> Profiles { get; }
    public IReadOnlyList<PublishedDemoTenant> Tenants { get; }
    public IReadOnlyList<PublishedDemoMembership> Memberships { get; }
    public IReadOnlyList<PublishedDemoSubscription> Subscriptions { get; }
}
