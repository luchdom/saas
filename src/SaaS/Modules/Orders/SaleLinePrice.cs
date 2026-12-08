using System.Text.Json.Serialization;
using SaaS.Modules.Catalog;

namespace SaaS.Modules.Orders;

internal sealed record SaleLinePrice(Guid TaxRateId, decimal Rate, decimal Entered, decimal Net, decimal Tax)
{
    [JsonIgnore]
    public decimal Payable => Net + Tax;

    public static SaleLinePrice? FromCatalog(CatalogItem? item, bool includesTax)
    {
        if (item is not
            {
                IsActive: true,
                IsAvailable: true,
                Currency: "BRL",
                Type: CatalogItemType.Product or CatalogItemType.Service,
                DisplayAmount: >= 0m,
                TaxRateId: not null,
                TaxRate: >= 0m
            })
        {
            return null;
        }

        var entered = item.DisplayAmount.Value;
        var rate = item.TaxRate.Value;
        var net = includesTax ? Round(entered / (1 + rate / 100m)) : entered;
        var payable = includesTax ? entered : Round(entered * (1 + rate / 100m));
        return new(item.TaxRateId.Value, rate, entered, net, payable - net);
    }

    internal static decimal Round(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);
}
