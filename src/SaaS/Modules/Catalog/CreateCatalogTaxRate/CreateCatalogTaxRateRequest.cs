namespace SaaS.Modules.Catalog.CreateCatalogTaxRate;

public sealed record CreateCatalogTaxRateRequest(string? Name, decimal? Rate)
{
    public override string ToString() => GetType().ToString();
}
