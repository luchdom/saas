using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Auth.GetAssistedAccessTargets;

public sealed class GetAssistedAccessTargetsEndpoint(IMediator mediator)
    : Endpoint<GetAssistedAccessTargetsRequest, IReadOnlyList<GetAssistedAccessTargetsResponse>>
{
    public override void Configure()
    {
        Get("/api/assisted-access/tenants/{tenantId:guid}/targets");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(GetAssistedAccessTargetsRequest req, CancellationToken ct)
    {
        var result = await mediator.Send(new GetAssistedAccessTargetsQuery(req.TenantId), ct);
        await this.SendResultAsync(result, GetAssistedAccessTargetsResponse.FromItems, ct);
    }
}
