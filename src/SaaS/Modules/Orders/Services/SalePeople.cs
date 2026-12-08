using SaaS.Modules.Customers;
using SaaS.Modules.Staff;

namespace SaaS.Modules.Orders.Services;

internal sealed record SalePeople(
    IReadOnlyDictionary<Guid, CustomerPickerEntry> Customers,
    IReadOnlyDictionary<Guid, StaffPickerEntry> Staff)
{
    public CustomerPickerEntry? Customer(Guid? id) =>
        id is { } key && Customers.GetValueOrDefault(key) is { } entry ? entry with { Email = null } : null;

    public StaffPickerEntry? Provider(Guid? id) =>
        id is { } key ? Staff.GetValueOrDefault(key) : null;

    public SaleDraft Refresh(SaleDraft draft, out bool detached)
    {
        var customer = Customer(draft.Customer?.Id);
        var recipient = Provider(draft.Tip.Recipient?.Id);
        var lines = draft.Lines.Select(line => line with { Provider = Provider(line.Provider?.Id) }).ToArray();
        detached = draft.Customer is not null && customer is null ||
            draft.Tip.Recipient is not null && recipient is null ||
            draft.Lines.Where((line, index) => line.Provider is not null && lines[index].Provider is null).Any();

        return draft with { Customer = customer, Lines = lines, Tip = draft.Tip with { Recipient = recipient } };
    }

    public SaleRegisterView Project(SaleRegister register, bool previouslyDetached = false, bool refreshActive = true)
    {
        var detached = false;
        var active = refreshActive && register.State.Active is { } draft ? Refresh(draft, out detached) : register.State.Active;
        var parked = register.State.Parked.Select(ticket => ticket with { Customer = Customer(ticket.Customer?.Id) }).ToArray();
        var parkedDetached = register.State.Parked.Where((ticket, index) => ticket.Customer is not null && parked[index].Customer is null).Any();
        var projected = register with { State = register.State with { Active = active, Parked = parked } };
        return new(projected, previouslyDetached || detached || parkedDetached);
    }
}
