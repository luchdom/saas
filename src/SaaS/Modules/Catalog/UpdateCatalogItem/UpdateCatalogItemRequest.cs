namespace SaaS.Modules.Catalog.UpdateCatalogItem;

public sealed record UpdateCatalogItemRequest : CatalogItemRequest
{
    public long ExpectedVersion { get; init; }
    public override string ToString() => GetType().ToString();
}
