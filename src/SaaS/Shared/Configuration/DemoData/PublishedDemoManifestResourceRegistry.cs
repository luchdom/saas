using System.Collections.Immutable;

namespace SaaS.Shared.Configuration.DemoData;

/// <summary>Only these compile-time-known assembly resources may provide published demo input.</summary>
public static class PublishedDemoManifestResourceRegistry
{
    public static ImmutableArray<PublishedDemoManifestResource> Core { get; } =
        ImmutableArray.Create(new PublishedDemoManifestResource("SaaS.Shared.Configuration.DemoData.Manifests.published-demo.v1.json"));
}
