namespace SaaS.Modules.Catalog.ListCatalogTaxRates;

public sealed record ListCatalogTaxRatesResponse(IReadOnlyList<CatalogTaxRateResponse> Rates)
{
    internal static ListCatalogTaxRatesResponse FromRates(IReadOnlyList<CatalogTaxRate> rates) =>
        new(rates.Select(CatalogTaxRateResponse.FromModel).ToArray());
}
