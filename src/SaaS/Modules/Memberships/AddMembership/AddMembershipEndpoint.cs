using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Memberships.AddMembership;

public sealed class AddMembershipEndpoint(IMediator mediator)
    : Endpoint<AddMembershipRequest, AddMembershipResponse>
{
    public override void Configure()
    {
        Post("/api/admin/tenants/{tenantId:guid}/members");
        AllowAnonymous();
    }

    public override async Task HandleAsync(AddMembershipRequest request, CancellationToken ct)
    {
        var role = Enum.Parse<MembershipRole>(request.Role, true);
        var result = await mediator.Send(new AddMembershipCommand(
            request.TenantId, request.Email, role, request.Reason), ct);
        await this.SendResultAsync(result, AddMembershipResponse.FromMembership, ct);
    }
}
