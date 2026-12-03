using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Auth.GetMe;

public sealed class GetMeHandler(
    ICurrentUserAccessor currentUserAccessor,
    IPlatformAccessAccessor platformAccessAccessor,
    IPlatformAuthorizationService platformAuthorizationService,
    IAuthAccountReader accountReader,
    ITenantRepository tenantRepository,
    IMembershipRepository membershipRepository) : IRequestHandler<GetMeQuery, Result<CurrentUserProfile>>
{
    public async Task<Result<CurrentUserProfile>> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        var platformAccess = platformAccessAccessor.Current;
        if (platformAccess is null)
        {
            return Result<CurrentUserProfile>.Unauthorized();
        }

        AuthAccountAccess? actor = null;
        AuthAccountAccess? effective = null;
        if (platformAccess.IsAssisted)
        {
            actor = await accountReader.GetByIdAsync(platformAccess.ActorUserId, cancellationToken);
            effective = await accountReader.GetByIdAsync(platformAccess.EffectiveUserId, cancellationToken);
            if (actor?.PlatformRole != platformAccess.ActorRole ||
                effective?.PlatformRole != platformAccess.EffectiveRole)
            {
                return Result<CurrentUserProfile>.Forbidden();
            }
        }

        var actorDisplayName = actor?.User.DisplayName ?? currentUserAccessor.DisplayName;
        var effectiveDisplayName = effective?.User.DisplayName ?? currentUserAccessor.DisplayName;
        if (string.IsNullOrWhiteSpace(actorDisplayName) || string.IsNullOrWhiteSpace(effectiveDisplayName))
        {
            return Result<CurrentUserProfile>.Unauthorized();
        }

        var memberships = await membershipRepository.ListForUserAsync(
            platformAccess.EffectiveUserId, cancellationToken);
        var membershipViews = new List<CurrentUserMembership>(memberships.Count);
        foreach (var membership in memberships)
        {
            var tenant = await tenantRepository.GetByIdAsync(membership.TenantId, cancellationToken);
            if (tenant is not null)
            {
                membershipViews.Add(new CurrentUserMembership(
                    membership, tenant.Id, tenant.Name, tenant.Slug, tenant.Status.ToString()));
            }
        }
        return Result<CurrentUserProfile>.Success(new CurrentUserProfile(
            platformAccess.EffectiveUserId,
            effectiveDisplayName,
            platformAccess.ActorUserId,
            actorDisplayName,
            platformAccess.ActorRole,
            platformAccess.EffectiveUserId,
            effectiveDisplayName,
            platformAccess.EffectiveRole,
            platformAccess.IsAssisted,
            platformAccess.AssistedAccessSessionId,
            platformAccess.AssistedTenantId,
            platformAuthorizationService.GetPermissions(platformAccess.EffectiveRole),
            membershipViews));
    }
}
