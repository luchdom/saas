using SaaS.Modules.Staff;

namespace SaaS.Modules.Orders;

public sealed record SaleDraftLineResponse(
    Guid Id,
    Guid CatalogItemId,
    string Type,
    string Name,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal,
    decimal Tax,
    decimal Total,
    StaffPickerEntryResponse? Provider,
    bool Available)
{
    internal static SaleDraftLineResponse FromLine(SaleDraftLine line) =>
        new(line.Id, line.CatalogItemId, line.Type.ToString(), line.Name, line.Quantity,
            line.Price.Payable, line.Price.Net * line.Quantity, line.Price.Tax * line.Quantity,
            line.Price.Payable * line.Quantity,
            line.Provider is { } provider ? StaffPickerEntryResponse.FromEntry(provider) : null, line.Available);
}
