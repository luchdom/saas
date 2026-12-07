using SaaS.Shared.Persistence;

namespace SaaS.Modules.Memberships;

/// <summary>Reads the persisted membership while blocking concurrent changes for the caller's transaction.</summary>
public interface IMembershipAuthorityReader
{
    Task<Membership?> GetForShareAsync(
        Guid tenantId, string userId, SharedRelationalTransaction transaction, CancellationToken cancellationToken);
}
