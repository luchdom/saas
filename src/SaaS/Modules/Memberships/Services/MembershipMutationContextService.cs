using Ardalis.Result;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Memberships.Services;

public sealed class MembershipMutationContextService(
    ITenantContextAccessor tenantContextAccessor,
    IPlatformAccessAccessor platformAccessAccessor,
    IMembershipRepository membershipRepository,
    IHttpContextAccessor httpContextAccessor)
{
    public async Task<Result<MembershipActor>> GetRequiredAsync(
        MembershipOperation operation,
        Guid routeTenantId,
        CancellationToken cancellationToken)
    {
        var current = platformAccessAccessor.Current;
        if (current is null)
        {
            return Result<MembershipActor>.Unauthorized();
        }

        var selected = tenantContextAccessor.GetRequiredTenantId();
        if (!selected.IsSuccess)
        {
            return Result<MembershipActor>.Invalid(selected.ValidationErrors);
        }

        var actor = new MembershipActor(
            current.ActorUserId,
            current.ActorRole,
            current.IsAssisted,
            selected.Value,
            httpContextAccessor.HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N"));
        if (current.IsAssisted || selected.Value != routeTenantId)
        {
            await membershipRepository.WriteDeniedAuditAsync(
                operation,
                routeTenantId,
                actor,
                current.IsAssisted ? "assisted_access_forbidden" : "tenant_context_mismatch",
                null,
                null,
                null,
                null,
                cancellationToken);
            return Result<MembershipActor>.Forbidden();
        }

        return Result<MembershipActor>.Success(actor);
    }

    public static Result<T> MapFailure<T>(Result<MembershipActor> result) => result.Status switch
    {
        ResultStatus.Unauthorized => Result<T>.Unauthorized(),
        ResultStatus.Invalid => Result<T>.Invalid(result.ValidationErrors),
        _ => Result<T>.Forbidden()
    };
}
