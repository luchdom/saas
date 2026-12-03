using Ardalis.Result;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;

namespace SaaS.Infrastructure.Tenancy;

public sealed class TenantAccessService(
    ITenantContextAccessor tenantContextAccessor,
    IPlatformAccessAccessor platformAccessAccessor,
    IPlatformAuthorizationService platformAuthorizationService,
    ITenantRepository tenantRepository,
    IMembershipRepository membershipRepository) : ITenantAccessService
{
    public async Task<Result<TenantAccessContext>> GetRequiredAsync(TenantAccessRequirement requirement, CancellationToken cancellationToken)
    {
        var tenantIdResult = tenantContextAccessor.GetRequiredTenantId();
        if (!tenantIdResult.IsSuccess)
        {
            return Result<TenantAccessContext>.Invalid(tenantIdResult.ValidationErrors);
        }

        var platformAccess = platformAccessAccessor.Current;
        if (platformAccess is null)
        {
            return Result<TenantAccessContext>.Unauthorized();
        }

        var tenant = await tenantRepository.GetByIdAsync(tenantIdResult.Value, cancellationToken);
        if (tenant is null)
        {
            return Result<TenantAccessContext>.NotFound(TenantErrors.NotFound);
        }

        if (tenant.Status is not TenantStatus.Active)
        {
            return Result<TenantAccessContext>.Forbidden();
        }

        if (platformAccess.IsAssisted && platformAccess.AssistedTenantId != tenant.Id)
        {
            return Result<TenantAccessContext>.Forbidden();
        }

        var membership = await membershipRepository.GetAsync(tenant.Id, platformAccess.UserId, cancellationToken);
        if (membership is not { Status: MembershipStatus.Active } &&
            (platformAccess.IsAssisted || !platformAuthorizationService.HasAccess(
                platformAccess,
                requirement == TenantAccessRequirement.Read
                    ? PlatformAccessRequirement.ReadTenantData
                    : PlatformAccessRequirement.WriteTenantData)))
        {
            return Result<TenantAccessContext>.Forbidden();
        }

        return Result<TenantAccessContext>.Success(new TenantAccessContext(
            tenant.Id,
            tenant.Name,
            tenant.Slug,
            tenant.Status,
            platformAccess.UserId,
            platformAccess.Role,
            membership is { Status: MembershipStatus.Active } ? membership.Role : null,
            TenantResolutionSource.Header));
    }
}
