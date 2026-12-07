using Ardalis.Result;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Auth;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Catalog;

internal sealed class CatalogManagementAccess(
    ITenantAccessService tenantAccess,
    IPlatformAccessAccessor platformAccess,
    IAuthAccountReader accountReader,
    IPosShopReader shopReader,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider timeProvider)
{
    internal async Task<Result<CatalogManager>> GetRequiredAsync(CancellationToken cancellationToken)
    {
        var actor = platformAccess.Current;
        if (actor is null)
            return Result<CatalogManager>.Unauthorized();
        if (actor.IsAssisted || actor.ActorRole != PlatformRole.User)
            return Result<CatalogManager>.Forbidden();

        var access = await tenantAccess.GetRequiredAsync(TenantAccessRequirement.Write, cancellationToken);
        if (!access.IsSuccess)
        {
            return access.Status switch
            {
                ResultStatus.Invalid => Result<CatalogManager>.Invalid(access.ValidationErrors),
                ResultStatus.NotFound => Result<CatalogManager>.NotFound(),
                ResultStatus.Unauthorized => Result<CatalogManager>.Unauthorized(),
                _ => Result<CatalogManager>.Forbidden()
            };
        }

        if (access.Value.TenantRole is not (MembershipRole.Owner or MembershipRole.Admin))
            return Result<CatalogManager>.Forbidden();

        var account = await accountReader.GetByIdAsync(actor.ActorUserId, cancellationToken);
        if (account is not { PlatformRole: PlatformRole.User } || !account.User.CanSignIn(timeProvider.GetUtcNow()))
            return Result<CatalogManager>.Forbidden();

        var tenantId = access.Value.TenantId;
        var shop = await shopReader.GetAsync(tenantId, cancellationToken);
        if (shop is null)
            return Result<CatalogManager>.NotFound();

        return Result<CatalogManager>.Success(new CatalogManager(tenantId, actor.ActorUserId,
            httpContextAccessor.HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N"), shop.PricesIncludeTax));
    }

    internal static Result<T> Failure<T>(Result<CatalogManager> access) => access.Status switch
    {
        ResultStatus.Invalid => Result<T>.Invalid(access.ValidationErrors),
        ResultStatus.NotFound => Result<T>.NotFound(),
        ResultStatus.Unauthorized => Result<T>.Unauthorized(),
        _ => Result<T>.Forbidden()
    };
}
