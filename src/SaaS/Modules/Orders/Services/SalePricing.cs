using SaaS.Modules.Catalog;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Orders.Services;

internal sealed class SalePricing(ICatalogRepository catalog)
{
    public Task<CatalogItem?> GetItemAsync(PosShop shop, Guid itemId, CancellationToken cancellationToken) =>
        catalog.GetByIdAsync(shop.TenantId, itemId, cancellationToken);

    public async Task<SaleDraft> RepriceAsync(PosShop shop, SaleDraft draft, CancellationToken cancellationToken)
    {
        var current = new Dictionary<Guid, CatalogItem?>();
        foreach (var itemId in draft.Lines.Select(line => line.CatalogItemId).Distinct())
            current[itemId] = await GetItemAsync(shop, itemId, cancellationToken);

        var lines = new SaleDraftLine[draft.Lines.Length];
        var changed = shop.PricesIncludeTax != draft.PricesIncludeTax;
        for (var index = 0; index < lines.Length; index++)
        {
            var line = draft.Lines[index];
            var item = current[line.CatalogItemId];
            var price = SaleLinePrice.FromCatalog(item, shop.PricesIncludeTax);
            if (price is null || item!.Type != line.Type)
            {
                lines[index] = line with { Available = false };
                continue;
            }

            changed |= line.Price != price;
            lines[index] = line with { Price = price, Name = item.Name, Available = true };
        }

        return (draft with { Lines = lines, PricesIncludeTax = shop.PricesIncludeTax, PricingChanged = changed }).NormalizeTip();
    }
}
