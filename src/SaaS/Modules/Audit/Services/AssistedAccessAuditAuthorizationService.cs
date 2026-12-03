using Ardalis.Result;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Auth;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Audit.Services;

public interface IAssistedAccessAuditAuthorizationService
{
    Task<Result<AssistedAccessAuditScope>> AuthorizeAsync(CancellationToken cancellationToken);
}

public sealed class AssistedAccessAuditAuthorizationService(
    IPlatformAccessAccessor platformAccessAccessor,
    IPlatformAuthorizationService authorizationService,
    ITenantContextAccessor tenantContextAccessor,
    IAuthAccountReader accountReader,
    ITenantRepository tenantRepository,
    IMembershipRepository membershipRepository,
    TimeProvider timeProvider) : IAssistedAccessAuditAuthorizationService
{
    public async Task<Result<AssistedAccessAuditScope>> AuthorizeAsync(CancellationToken cancellationToken)
    {
        var current = platformAccessAccessor.Current;
        if (current is null) return Result<AssistedAccessAuditScope>.Unauthorized();
        if (current.IsAssisted || current.ActorUserId != current.EffectiveUserId)
            return Result<AssistedAccessAuditScope>.Forbidden();
        var account = await accountReader.GetByIdAsync(current.ActorUserId, cancellationToken);
        if (account?.PlatformRole != current.ActorRole || !account.User.CanSignIn(timeProvider.GetUtcNow()))
            return Result<AssistedAccessAuditScope>.Forbidden();
        if (current.ActorRole is PlatformRole.Support or PlatformRole.Admin)
            return authorizationService.HasAccess(current.ActorRole, PlatformAccessRequirement.StartAssistedAccess)
                ? Result<AssistedAccessAuditScope>.Success(new(current.ActorUserId, null, true))
                : Result<AssistedAccessAuditScope>.Forbidden();
        if (current.ActorRole is not PlatformRole.User)
            return Result<AssistedAccessAuditScope>.Forbidden();
        var selected = tenantContextAccessor.GetRequiredTenantId();
        if (!selected.IsSuccess)
            return Result<AssistedAccessAuditScope>.Invalid(selected.ValidationErrors);
        var tenant = await tenantRepository.GetByIdAsync(selected.Value, cancellationToken);
        var membership = await membershipRepository.GetAsync(selected.Value, current.ActorUserId, cancellationToken);
        return tenant?.Status is TenantStatus.Active &&
               membership is { Status: MembershipStatus.Active, Role: MembershipRole.Owner }
            ? Result<AssistedAccessAuditScope>.Success(new(null, selected.Value, false))
            : Result<AssistedAccessAuditScope>.Forbidden();
    }
}
