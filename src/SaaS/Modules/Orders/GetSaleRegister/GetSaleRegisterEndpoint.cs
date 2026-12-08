using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Orders.GetSaleRegister;

public sealed class GetSaleRegisterEndpoint(IMediator mediator) : EndpointWithoutRequest<SaleRegisterResponse>
{
    public override void Configure()
    {
        Get("/api/pos/sale-drafts");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(CancellationToken ct) =>
        await this.SendResultAsync(await mediator.Send(new GetSaleRegisterQuery(), ct), SaleRegisterResponse.FromView, ct);
}
