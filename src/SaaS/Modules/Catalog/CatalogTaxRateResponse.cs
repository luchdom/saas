namespace SaaS.Modules.Catalog;

public sealed record CatalogTaxRateResponse(Guid Id, string Name, decimal Rate)
{
    internal static CatalogTaxRateResponse FromModel(CatalogTaxRate rate) => new(rate.Id, rate.Name, rate.Rate);
}
