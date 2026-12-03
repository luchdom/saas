using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Auth.GetAssistedAccessStatus;

public sealed class GetAssistedAccessStatusEndpoint(IMediator mediator)
    : EndpointWithoutRequest<GetAssistedAccessStatusResponse>
{
    public override void Configure()
    {
        Get("/api/assisted-access/session");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new GetAssistedAccessStatusQuery(), ct);
        await this.SendResultAsync(result, static status => status, ct);
    }
}
