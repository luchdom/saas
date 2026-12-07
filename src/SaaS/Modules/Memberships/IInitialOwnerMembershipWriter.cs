using SaaS.Shared.Persistence;

namespace SaaS.Modules.Memberships;

public interface IInitialOwnerMembershipWriter
{
    Task AddAsync(Guid tenantId, string ownerId, DateTime now, SharedRelationalTransaction transaction,
        CancellationToken cancellationToken);

    Task<bool> IsActiveOwnerAsync(Guid tenantId, string ownerId, SharedRelationalTransaction transaction,
        CancellationToken cancellationToken);
}
