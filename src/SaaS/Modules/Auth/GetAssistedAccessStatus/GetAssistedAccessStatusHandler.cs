using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Auth.GetAssistedAccessStatus;

public sealed class GetAssistedAccessStatusHandler(
    IPlatformAccessAccessor platformAccessAccessor,
    IAssistedAccessService assistedAccessService,
    IAuthAccountReader accountReader,
    ITenantRepository tenantRepository,
    IMembershipRepository membershipRepository)
    : IRequestHandler<GetAssistedAccessStatusQuery, Result<GetAssistedAccessStatusResponse>>
{
    public async Task<Result<GetAssistedAccessStatusResponse>> Handle(
        GetAssistedAccessStatusQuery request,
        CancellationToken cancellationToken)
    {
        var current = platformAccessAccessor.Current;
        if (current?.AssistedAccessSessionId is not Guid sessionId || !current.IsAssisted)
        {
            return Result<GetAssistedAccessStatusResponse>.Forbidden();
        }

        var session = await assistedAccessService.GetStatusAsync(sessionId, cancellationToken);
        if (!session.IsSuccess)
        {
            return Result<GetAssistedAccessStatusResponse>.Forbidden();
        }

        var actor = await accountReader.GetByIdAsync(current.ActorUserId, cancellationToken);
        var effective = await accountReader.GetByIdAsync(current.EffectiveUserId, cancellationToken);
        var tenant = await tenantRepository.GetByIdAsync(session.Value.TenantId, cancellationToken);
        var membership = await membershipRepository.GetAsync(
            session.Value.TenantId,
            current.EffectiveUserId,
            cancellationToken);
        if (actor is null || effective is null || tenant is null || membership is null)
        {
            return Result<GetAssistedAccessStatusResponse>.Forbidden();
        }

        return Result<GetAssistedAccessStatusResponse>.Success(new GetAssistedAccessStatusResponse(
            session.Value.Id,
            session.Value.Status.ToString(),
            new AssistedAccessIdentityResponse(actor.User.Id, actor.User.DisplayName, current.ActorRole.ToString()),
            new AssistedAccessEffectiveIdentityResponse(
                effective.User.Id,
                effective.User.DisplayName,
                current.EffectiveRole.ToString(),
                membership.Role.ToString()),
            new AssistedAccessTenantResponse(tenant.Id, tenant.Name, tenant.Slug),
            session.Value.CreatedAtUtc,
            session.Value.ExpiresAtUtc,
            true));
    }
}
