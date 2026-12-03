using System.Collections.Immutable;

namespace SaaS.Modules.Catalog.Data.DemoData;

public sealed class CatalogDemoManifest(IEnumerable<PublishedDemoCatalogItem> items)
{
    public const string SchemaVersion = "1";
    public IReadOnlyList<PublishedDemoCatalogItem> Items { get; } = items.ToImmutableArray();
}
