using SaaS.Modules.Customers;
using SaaS.Modules.Staff;

namespace SaaS.Modules.Orders.Services;

internal sealed class SalePeopleReader(ICustomerPickerReader customers, IStaffPickerReader staff)
{
    public async Task<SaleRegisterView> ProjectAsync(Guid tenantId, SaleRegister register, CancellationToken cancellationToken) =>
        (await ReadAsync(tenantId, register.State, null, null, null, cancellationToken)).Project(register);

    public async Task<SalePeople> ReadAsync(
        Guid tenantId,
        SaleRegisterState register,
        SaleDraft? resumed,
        Guid? selectedCustomer,
        Guid? selectedStaff,
        CancellationToken cancellationToken)
    {
        var customerIds = new HashSet<Guid>();
        var staffIds = new HashSet<Guid>();
        Add(customerIds, selectedCustomer);
        Add(staffIds, selectedStaff);
        foreach (var parked in register.Parked)
            Add(customerIds, parked.Customer?.Id);
        AddPeople(register.Active);
        AddPeople(resumed);

        // Each read is scoped to active picker entries in the already-authorized tenant.
        var customerEntries = customerIds.Count == 0
            ? new Dictionary<Guid, CustomerPickerEntry>()
            : await customers.GetPickersAsync(tenantId, [.. customerIds], cancellationToken);
        var staffEntries = staffIds.Count == 0
            ? new Dictionary<Guid, StaffPickerEntry>()
            : await staff.GetPickersAsync(tenantId, [.. staffIds], cancellationToken);
        return new(customerEntries, staffEntries);

        void AddPeople(SaleDraft? draft)
        {
            if (draft is null)
                return;

            Add(customerIds, draft.Customer?.Id);
            Add(staffIds, draft.Tip.Recipient?.Id);
            foreach (var line in draft.Lines)
                Add(staffIds, line.Provider?.Id);
        }
    }

    public Task<StaffPickerEntry?> GetDefaultProviderAsync(
        Guid tenantId, SaleDraft draft, CancellationToken cancellationToken) =>
        draft.FirstProvider() is { } provider
            ? Task.FromResult<StaffPickerEntry?>(provider)
            : staff.GetFirstPickerAsync(tenantId, cancellationToken);

    private static void Add(HashSet<Guid> ids, Guid? id)
    {
        if (id is { } key)
            ids.Add(key);
    }
}
