namespace SaaS.Modules.Catalog.ListCatalog;

public sealed record ListCatalogRequest
{
    public string? Type { get; init; }
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 24;

    public override string ToString() => GetType().ToString();
}
