using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Auth.GetAssistedAccessTenants;

public sealed class GetAssistedAccessTenantsEndpoint(IMediator mediator)
    : EndpointWithoutRequest<IReadOnlyList<GetAssistedAccessTenantsResponse>>
{
    public override void Configure()
    {
        Get("/api/assisted-access/tenants");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new GetAssistedAccessTenantsQuery(), ct);
        await this.SendResultAsync(result, GetAssistedAccessTenantsResponse.FromItems, ct);
    }
}
