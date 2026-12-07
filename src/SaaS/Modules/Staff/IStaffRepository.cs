using Ardalis.Result;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Staff;

internal interface IStaffRepository
{
    Task<StaffPage<StaffProfile>> ListAsync(Guid tenantId, string? search, int page, int pageSize,
        CancellationToken cancellationToken);
    Task<StaffProfile?> GetAsync(Guid tenantId, Guid id, CancellationToken cancellationToken);
    Task<StaffPage<StaffPickerEntry>> ListPickerAsync(Guid tenantId, string? search, int page, int pageSize,
        CancellationToken cancellationToken);
    Task<StaffPickerEntry?> GetPickerAsync(Guid tenantId, Guid id, CancellationToken cancellationToken);
    Task<Result<StaffProfile>> CreateAsync(PersonDirectoryActor actor, Guid requestId, StaffDetails details,
        CancellationToken cancellationToken);
    Task<Result<StaffProfile>> UpdateAsync(PersonDirectoryActor actor, Guid id, long expectedVersion,
        StaffDetails details, CancellationToken cancellationToken);
    Task<Result<StaffProfile>> ArchiveAsync(PersonDirectoryActor actor, Guid id, long expectedVersion,
        CancellationToken cancellationToken);
}
