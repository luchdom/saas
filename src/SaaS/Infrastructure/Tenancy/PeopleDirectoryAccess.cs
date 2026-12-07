using Ardalis.Result;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Auth;
using SaaS.Modules.Memberships;
using SaaS.Shared.Persistence;

namespace SaaS.Infrastructure.Tenancy;

internal sealed class PeopleDirectoryAccess(
    ITenantAccessService tenantAccess,
    IPlatformAccessAccessor platformAccess,
    IAuthAccountReader accountReader,
    IMembershipAccountReader accounts,
    IMembershipTenantReader tenants,
    IMembershipAuthorityReader memberships,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider timeProvider)
{
    internal async Task<Result<PersonDirectoryActor>> GetRequiredAsync(bool managerOnly, CancellationToken cancellationToken)
    {
        var actor = platformAccess.Current;
        if (actor is null)
            return Result<PersonDirectoryActor>.Unauthorized();
        if (actor.IsAssisted || actor.ActorRole != PlatformRole.User)
            return Result<PersonDirectoryActor>.Forbidden();

        var access = await tenantAccess.GetRequiredAsync(TenantAccessRequirement.Read, cancellationToken);
        if (!access.IsSuccess)
        {
            return access.Status switch
            {
                ResultStatus.Invalid => Result<PersonDirectoryActor>.Invalid(access.ValidationErrors),
                ResultStatus.NotFound => Result<PersonDirectoryActor>.NotFound(),
                ResultStatus.Unauthorized => Result<PersonDirectoryActor>.Unauthorized(),
                _ => Result<PersonDirectoryActor>.Forbidden()
            };
        }

        if (!IsAllowed(access.Value.TenantRole, managerOnly))
            return Result<PersonDirectoryActor>.Forbidden();

        var account = await accountReader.GetByIdAsync(actor.ActorUserId, cancellationToken);
        if (account is not { PlatformRole: PlatformRole.User } || !account.User.CanSignIn(timeProvider.GetUtcNow()))
            return Result<PersonDirectoryActor>.Forbidden();

        return Result<PersonDirectoryActor>.Success(new(
            access.Value.TenantId,
            actor.ActorUserId,
            httpContextAccessor.HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N")));
    }

    internal async Task<bool> CanWriteAsync(
        PersonDirectoryActor actor, bool managerOnly, SharedRelationalTransaction transaction, CancellationToken cancellationToken)
    {
        // Keep the authority locks in the same order as membership mutations.
        await accounts.LockAuthorityAsync(transaction, cancellationToken);
        var tenant = await tenants.GetAsync(actor.TenantId, transaction, lockForShare: true, cancellationToken);
        if (tenant is not { IsActive: true })
            return false;

        var account = await accounts.GetByIdAsync(actor.UserId, transaction, lockForShare: true, cancellationToken);
        if (account is not { CanSignIn: true, PlatformRole: PlatformRole.User })
            return false;

        var membership = await memberships.GetForShareAsync(actor.TenantId, actor.UserId, transaction, cancellationToken);
        return membership is { Status: MembershipStatus.Active } && IsAllowed(membership.Role, managerOnly);
    }

    private static bool IsAllowed(MembershipRole? role, bool managerOnly) =>
        role is MembershipRole.Owner or MembershipRole.Admin || (!managerOnly && role is MembershipRole.Member);

    internal static Result<T> Failure<T>(Result<PersonDirectoryActor> access) => access.Status switch
    {
        ResultStatus.Invalid => Result<T>.Invalid(access.ValidationErrors),
        ResultStatus.NotFound => Result<T>.NotFound(),
        ResultStatus.Unauthorized => Result<T>.Unauthorized(),
        _ => Result<T>.Forbidden()
    };
}
