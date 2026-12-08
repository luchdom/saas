namespace SaaS.Modules.Customers;

/// <summary>Active, tenant-scoped picker entries for a previously authorized caller.</summary>
public interface ICustomerPickerReader
{
    Task<IReadOnlyDictionary<Guid, CustomerPickerEntry>> GetPickersAsync(
        Guid tenantId, Guid[] ids, CancellationToken cancellationToken);
}
