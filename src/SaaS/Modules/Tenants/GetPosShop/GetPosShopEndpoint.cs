using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Tenants.GetPosShop;

public sealed class GetPosShopEndpoint(IMediator mediator) : EndpointWithoutRequest<GetPosShopResponse>
{
    public override void Configure()
    {
        Get("/api/pos/shop");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new GetPosShopQuery(), ct);
        await this.SendResultAsync(result, GetPosShopResponse.FromShop, ct);
    }
}
