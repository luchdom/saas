using SaaS.Modules.Customers;

namespace SaaS.Modules.Orders;

public sealed record SaleDraftResponse(
    Guid Id,
    CustomerPickerResponse? Customer,
    IReadOnlyList<SaleDraftLineResponse> Lines,
    SaleTipResponse Tip,
    decimal Subtotal,
    decimal Tax,
    decimal Total,
    bool PricesIncludeTax,
    bool PricingChanged)
{
    internal static SaleDraftResponse FromDraft(SaleDraft draft) =>
        new(draft.Id, draft.Customer is { } customer ? CustomerPickerResponse.FromModel(customer) : null,
            draft.Lines.Select(SaleDraftLineResponse.FromLine).ToArray(),
            SaleTipResponse.FromDraft(draft), draft.Subtotal, draft.Tax, draft.Total,
            draft.PricesIncludeTax, draft.PricingChanged);
}
