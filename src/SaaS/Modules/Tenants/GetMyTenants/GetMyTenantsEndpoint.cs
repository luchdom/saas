using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Tenants.GetMyTenants;

public sealed class GetMyTenantsEndpoint(IMediator mediator) : EndpointWithoutRequest<IReadOnlyList<GetMyTenantsResponse>>
{
    public override void Configure()
    {
        Get("/api/me/tenants");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new GetMyTenantsQuery(), ct);
        await this.SendResultAsync(result, GetMyTenantsResponse.FromItems, ct);
    }
}
