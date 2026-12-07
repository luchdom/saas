using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Customers.GetCustomerPickerEntry;

public sealed class GetCustomerPickerEntryEndpoint(IMediator mediator) : EndpointWithoutRequest<CustomerPickerResponse>
{
    public override void Configure()
    {
        Get("/api/clients/picker/{id:guid}");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new GetCustomerPickerEntryQuery(Route<Guid>("id")), ct);
        await this.SendResultAsync(result, CustomerPickerResponse.FromModel, ct);
    }
}
