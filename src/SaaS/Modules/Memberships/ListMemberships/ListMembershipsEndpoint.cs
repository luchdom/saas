using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Memberships.ListMemberships;

public sealed class ListMembershipsEndpoint(IMediator mediator)
    : Endpoint<ListMembershipsRequest, ListMembershipsResponse>
{
    public override void Configure()
    {
        Get("/api/admin/tenants/{tenantId:guid}/members");
        AllowAnonymous();
    }

    public override async Task HandleAsync(ListMembershipsRequest req, CancellationToken ct)
    {
        var status = Enum.TryParse<MembershipStatus>(req.Status, true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : MembershipStatus.Active;
        var result = await mediator.Send(new ListMembershipsQuery(
            req.TenantId, req.Page, req.PageSize, req.Search, status), ct);
        await this.SendResultAsync(result, ListMembershipsResponse.FromPage, ct);
    }
}
