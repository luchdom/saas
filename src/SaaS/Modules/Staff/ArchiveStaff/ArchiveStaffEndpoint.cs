using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Staff.ArchiveStaff;

public sealed class ArchiveStaffEndpoint(IMediator mediator) : EndpointWithoutRequest<EmptyResponse>
{
    public override void Configure()
    {
        Delete("/api/staff/{id:guid}");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new ArchiveStaffCommand(Route<Guid>("id"),
            Query<long>("expectedVersion", isRequired: false)), ct);
        if (result.IsSuccess)
            await HttpContext.Response.SendNoContentAsync(ct);
        else
            await this.SendResultAsync(result, static _ => EmptyResponse.Instance, ct);
    }
}
