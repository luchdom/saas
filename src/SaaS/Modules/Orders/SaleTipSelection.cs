using SaaS.Modules.Staff;

namespace SaaS.Modules.Orders;

internal sealed record SaleTipSelection(string Mode, decimal Value, StaffPickerEntry? Recipient)
{
    internal static readonly SaleTipSelection None = new("none", 0m, null);
}
