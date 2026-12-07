using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Memberships;
using SaaS.Shared.Persistence;

namespace SaaS.Modules.Catalog.Data.Repositories;

internal sealed class CatalogMutationAuthorization(
    IMembershipAccountReader accounts,
    IMembershipTenantReader tenants,
    IMembershipAuthorityReader memberships)
{
    internal async Task<bool> CanManageAsync(
        CatalogManager manager, SharedRelationalTransaction transaction, CancellationToken cancellationToken)
    {
        // Match the lock order used by membership administration.
        await accounts.LockAuthorityAsync(transaction, cancellationToken);
        var tenant = await tenants.GetAsync(manager.TenantId, transaction, lockForShare: true, cancellationToken);
        if (tenant is not { IsActive: true })
            return false;

        var account = await accounts.GetByIdAsync(manager.UserId, transaction, lockForShare: true, cancellationToken);
        if (account is not { CanSignIn: true, PlatformRole: PlatformRole.User })
            return false;

        var membership = await memberships.GetForShareAsync(manager.TenantId, manager.UserId, transaction, cancellationToken);
        return membership is { Status: MembershipStatus.Active, Role: MembershipRole.Owner or MembershipRole.Admin };
    }
}
