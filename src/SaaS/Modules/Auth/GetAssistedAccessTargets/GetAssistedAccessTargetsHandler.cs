using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Auth.GetAssistedAccessTargets;

public sealed class GetAssistedAccessTargetsHandler(
    IAssistedAccessService assistedAccessService,
    IPlatformAccessAccessor platformAccessAccessor,
    IAuthAccountReader accountReader,
    ITenantRepository tenantRepository,
    IMembershipRepository membershipRepository,
    TimeProvider timeProvider)
    : IRequestHandler<GetAssistedAccessTargetsQuery, Result<IReadOnlyList<AssistedAccessTarget>>>
{
    public async Task<Result<IReadOnlyList<AssistedAccessTarget>>> Handle(
        GetAssistedAccessTargetsQuery request,
        CancellationToken cancellationToken)
    {
        var actor = await assistedAccessService.ValidateActorAsync(cancellationToken);
        if (!actor.IsSuccess)
        {
            return actor.Status is ResultStatus.Unauthorized
                ? Result<IReadOnlyList<AssistedAccessTarget>>.Unauthorized()
                : Result<IReadOnlyList<AssistedAccessTarget>>.Forbidden();
        }

        var tenant = await tenantRepository.GetByIdAsync(request.TenantId, cancellationToken);
        if (tenant is null)
        {
            return Result<IReadOnlyList<AssistedAccessTarget>>.NotFound();
        }
        if (tenant.Status is not TenantStatus.Active)
        {
            return Result<IReadOnlyList<AssistedAccessTarget>>.Forbidden();
        }

        var memberships = (await membershipRepository.ListAsync(
            request.TenantId, MembershipStatus.Active, null, 1, 100, cancellationToken)).Items;
        var accounts = await accountReader.ListByIdsAsync(
            memberships.Select(membership => membership.UserId).ToArray(),
            cancellationToken);
        var accountsById = accounts.ToDictionary(account => account.User.Id, StringComparer.Ordinal);
        var actorId = platformAccessAccessor.Current?.ActorUserId;
        var now = timeProvider.GetUtcNow();
        var targets = memberships
            .Where(membership => !string.Equals(membership.UserId, actorId, StringComparison.Ordinal))
            .Select(membership => (membership, account: accountsById.GetValueOrDefault(membership.UserId)))
            .Where(item => item.account?.PlatformRole is PlatformRole.User && item.account.User.CanSignIn(now))
            .OrderBy(item => item.account!.User.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.account!.User.Id, StringComparer.Ordinal)
            .Take(100)
            .Select(item => new AssistedAccessTarget(
                item.account!.User.Id,
                item.account.User.DisplayName,
                PlatformRole.User,
                item.membership.Role))
            .ToList();

        return Result<IReadOnlyList<AssistedAccessTarget>>.Success(targets);
    }
}
