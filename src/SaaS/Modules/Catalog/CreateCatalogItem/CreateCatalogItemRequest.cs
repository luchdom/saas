namespace SaaS.Modules.Catalog.CreateCatalogItem;

public sealed record CreateCatalogItemRequest : CatalogItemRequest
{
    public Guid RequestId { get; init; }
    public override string ToString() => GetType().ToString();
}
