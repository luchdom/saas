using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Infrastructure.Authentication;
using SaaS.Shared.Results;

namespace SaaS.Modules.Auth.EndAssistedAccess;

public sealed class EndAssistedAccessEndpoint(IMediator mediator)
    : EndpointWithoutRequest<EndAssistedAccessResponse>
{
    public override void Configure()
    {
        Delete("/api/assisted-access/session");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (!AssistedAccessSessionReference.TryRead(HttpContext.Request, out var sessionId))
        {
            await HttpContext.Response.SendForbiddenAsync(ct);
            return;
        }

        var result = await mediator.Send(new EndAssistedAccessCommand(sessionId), ct);
        await this.SendResultAsync(result, EndAssistedAccessResponse.FromSession, ct);
    }
}
