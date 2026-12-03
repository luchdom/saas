using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Memberships.DeactivateMembership;

public sealed class DeactivateMembershipEndpoint(IMediator mediator)
    : Endpoint<DeactivateMembershipRequest, DeactivateMembershipResponse>
{
    public override void Configure()
    {
        Delete("/api/admin/tenants/{tenantId:guid}/members/{membershipId:guid}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(DeactivateMembershipRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new DeactivateMembershipCommand(
            request.TenantId,
            request.MembershipId,
            request.ExpectedVersion,
            request.Reason), ct);
        await this.SendResultAsync(result, DeactivateMembershipResponse.FromMembership, ct);
    }
}
