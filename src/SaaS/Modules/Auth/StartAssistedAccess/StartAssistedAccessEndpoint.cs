using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Auth.StartAssistedAccess;

public sealed class StartAssistedAccessEndpoint(IMediator mediator)
    : Endpoint<StartAssistedAccessRequest, StartAssistedAccessResponse>
{
    public override void Configure()
    {
        Post("/api/assisted-access/sessions");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(StartAssistedAccessRequest req, CancellationToken ct)
    {
        var result = await mediator.Send(new StartAssistedAccessCommand(
            req.TenantId,
            req.TargetUserId,
            req.Reason,
            req.DurationMinutes), ct);
        await this.SendResultAsync(result, StartAssistedAccessResponse.FromSession, ct);
    }
}
