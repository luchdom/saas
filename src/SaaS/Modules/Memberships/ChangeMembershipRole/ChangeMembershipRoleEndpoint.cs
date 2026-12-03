using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Memberships.ChangeMembershipRole;

public sealed class ChangeMembershipRoleEndpoint(IMediator mediator)
    : Endpoint<ChangeMembershipRoleRequest, ChangeMembershipRoleResponse>
{
    public override void Configure()
    {
        Put("/api/admin/tenants/{tenantId:guid}/members/{membershipId:guid}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(ChangeMembershipRoleRequest request, CancellationToken ct)
    {
        var role = Enum.Parse<MembershipRole>(request.Role, true);
        var result = await mediator.Send(new ChangeMembershipRoleCommand(
            request.TenantId,
            request.MembershipId,
            role,
            request.ExpectedVersion,
            request.Reason), ct);
        await this.SendResultAsync(result, ChangeMembershipRoleResponse.FromMembership, ct);
    }
}
