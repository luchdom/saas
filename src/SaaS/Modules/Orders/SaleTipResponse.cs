using SaaS.Modules.Staff;

namespace SaaS.Modules.Orders;

public sealed record SaleTipResponse(string Mode, decimal Value, decimal Amount, StaffPickerEntryResponse? Recipient)
{
    internal static SaleTipResponse FromDraft(SaleDraft draft) =>
        new(draft.Tip.Mode, draft.Tip.Value, draft.TipAmount,
            draft.Tip.Recipient is { } recipient ? StaffPickerEntryResponse.FromEntry(recipient) : null);
}
