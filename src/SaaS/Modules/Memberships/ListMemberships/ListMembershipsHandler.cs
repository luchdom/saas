using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Auth;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Memberships.ListMemberships;

public sealed class ListMembershipsHandler(
    ITenantContextAccessor tenantContextAccessor,
    IPlatformAccessAccessor platformAccessAccessor,
    IPlatformAuthorizationService platformAuthorizationService,
    IAuthAccountReader accountReader,
    IMembershipAccountReader membershipAccountReader,
    IMembershipRepository membershipRepository,
    ITenantRepository tenantRepository,
    TimeProvider timeProvider)
    : IRequestHandler<ListMembershipsQuery, Result<MembershipListPage>>
{
    public async Task<Result<MembershipListPage>> Handle(
        ListMembershipsQuery request,
        CancellationToken cancellationToken)
    {
        var current = platformAccessAccessor.Current;
        if (current is null)
        {
            return Result<MembershipListPage>.Unauthorized();
        }
        var selected = tenantContextAccessor.GetRequiredTenantId();
        if (!selected.IsSuccess)
        {
            return Result<MembershipListPage>.Invalid(selected.ValidationErrors);
        }
        if (current.IsAssisted || selected.Value != request.TenantId)
        {
            return Result<MembershipListPage>.Forbidden();
        }

        var actor = await accountReader.GetByIdAsync(current.ActorUserId, cancellationToken);
        var tenant = await tenantRepository.GetByIdAsync(request.TenantId, cancellationToken);
        if (actor?.PlatformRole != current.ActorRole || !actor.User.CanSignIn(timeProvider.GetUtcNow()) ||
            tenant is null)
        {
            return Result<MembershipListPage>.Forbidden();
        }
        if (tenant.Status is not TenantStatus.Active)
        {
            return Result<MembershipListPage>.Forbidden();
        }

        var actorMembership = await membershipRepository.GetAsync(
            request.TenantId, current.ActorUserId, cancellationToken);
        var platformRead = platformAuthorizationService.HasAccess(
            current.ActorRole, PlatformAccessRequirement.ReadTenantData);
        var tenantRead = actorMembership is { Status: MembershipStatus.Active } &&
            actorMembership.Role is MembershipRole.Owner or MembershipRole.Admin;
        if (!platformRead && !tenantRead)
        {
            return Result<MembershipListPage>.Forbidden();
        }

        IReadOnlyCollection<string>? accountIds = null;
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var tenantIds = await membershipRepository.ListUserIdsAsync(
                request.TenantId, request.Status, 5_001, cancellationToken);
            if (tenantIds.Count > 5_000)
            {
                return InvalidSearch();
            }
            var matches = await membershipAccountReader.SearchUserIdsAsync(
                tenantIds, request.Search.Trim(), 500, cancellationToken);
            if (matches.Truncated)
            {
                return InvalidSearch();
            }
            accountIds = matches.UserIds;
        }

        var page = await membershipRepository.ListAsync(
            request.TenantId, request.Status, accountIds, request.Page, request.PageSize, cancellationToken);
        var accounts = await accountReader.ListByIdsAsync(
            page.Items.Select(item => item.UserId).ToArray(), cancellationToken);
        var byId = accounts.ToDictionary(item => item.User.Id, StringComparer.Ordinal);
        return Result<MembershipListPage>.Success(new MembershipListPage(
            page.Items.Select(item => new MembershipListItem(
                item,
                byId.TryGetValue(item.UserId, out var account)
                    ? new MembershipAccount(
                        account.User.Id,
                        account.User.Email,
                        account.User.DisplayName,
                        account.PlatformRole,
                        account.User.CanSignIn(timeProvider.GetUtcNow()))
                    : null)).ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount));
    }

    private static Result<MembershipListPage> InvalidSearch() =>
        Result<MembershipListPage>.Invalid(new ValidationError
        {
            Identifier = "Search",
            ErrorMessage = MembershipErrors.SearchTooBroad
        });
}
