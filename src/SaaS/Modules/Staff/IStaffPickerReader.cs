namespace SaaS.Modules.Staff;

/// <summary>Active, tenant-scoped picker entries for a previously authorized caller.</summary>
public interface IStaffPickerReader
{
    Task<IReadOnlyDictionary<Guid, StaffPickerEntry>> GetPickersAsync(
        Guid tenantId, Guid[] ids, CancellationToken cancellationToken);

    Task<StaffPickerEntry?> GetFirstPickerAsync(Guid tenantId, CancellationToken cancellationToken);
}
