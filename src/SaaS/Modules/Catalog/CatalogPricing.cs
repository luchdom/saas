namespace SaaS.Modules.Catalog;

internal static class CatalogPricing
{
    internal static decimal? PayablePrice(CatalogItem item, bool pricesIncludeTax) =>
        PayablePrice(item.DisplayAmount, item.TaxRate, pricesIncludeTax);

    internal static decimal? PayablePrice(decimal? price, decimal? rate, bool pricesIncludeTax) =>
        pricesIncludeTax || price is null || rate is null
            ? price
            : decimal.Round(price.Value * (1m + rate.Value / 100m), 2, MidpointRounding.AwayFromZero);
}
