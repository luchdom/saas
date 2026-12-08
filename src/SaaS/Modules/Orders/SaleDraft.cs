using System.Text.Json.Serialization;
using SaaS.Modules.Customers;
using SaaS.Modules.Staff;

namespace SaaS.Modules.Orders;

internal sealed record SaleDraft(
    Guid Id,
    long TicketNumber,
    DateTimeOffset? ParkedAtUtc,
    bool PricesIncludeTax,
    CustomerPickerEntry? Customer,
    SaleDraftLine[] Lines,
    SaleTipSelection Tip,
    bool PricingChanged = false)
{
    [JsonIgnore]
    public int UnitCount => Lines.Sum(line => line.Quantity);
    [JsonIgnore]
    public decimal Subtotal => Lines.Sum(line => line.Price.Net * line.Quantity);
    [JsonIgnore]
    public decimal Tax => Lines.Sum(line => line.Price.Tax * line.Quantity);
    [JsonIgnore]
    public decimal Total => Subtotal + Tax + TipAmount;

    [JsonIgnore]
    public decimal TipAmount => Tip.Mode switch
    {
        "amount" => Tip.Value,
        "percent" => SaleLinePrice.Round(TipBase() * Tip.Value / 100m),
        _ => 0m
    };

    public SaleDraft NormalizeTip() => Lines.Length == 0
        ? this with { Tip = SaleTipSelection.None }
        : TipAmount == 0 && Tip.Recipient is not null
            ? this with { Tip = Tip with { Recipient = null } }
            : this;

    public StaffPickerEntry? FirstProvider() =>
        Lines.Select(line => line.Provider).FirstOrDefault(provider => provider is not null);

    private decimal TipBase()
    {
        var services = Lines.Where(line => line.Type == Catalog.CatalogItemType.Service)
            .Sum(line => line.Price.Net * line.Quantity);
        return services > 0m ? services : Subtotal;
    }
}
