using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Customers.ArchiveCustomer;

public sealed class ArchiveCustomerEndpoint(IMediator mediator) : EndpointWithoutRequest<EmptyResponse>
{
    public override void Configure()
    {
        Delete("/api/clients/{id:guid}");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new ArchiveCustomerCommand(Route<Guid>("id"), Query<long>("expectedVersion", isRequired: false)), ct);
        if (result.IsSuccess)
            await HttpContext.Response.SendNoContentAsync(ct);
        else
            await this.SendResultAsync(result, static _ => EmptyResponse.Instance, ct);
    }
}
