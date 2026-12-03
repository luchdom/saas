using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Tenants.GetAdminTenants;

public sealed class GetAdminTenantsEndpoint(IMediator mediator) : EndpointWithoutRequest<IReadOnlyList<GetAdminTenantsResponse>>
{
    public override void Configure()
    {
        Get("/api/admin/tenants");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new GetAdminTenantsQuery(), ct);
        await this.SendResultAsync(result, GetAdminTenantsResponse.FromItems, ct);
    }
}
