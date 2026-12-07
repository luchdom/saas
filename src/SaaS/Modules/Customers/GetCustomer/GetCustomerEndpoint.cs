using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Customers.GetCustomer;

public sealed class GetCustomerEndpoint(IMediator mediator) : EndpointWithoutRequest<CustomerResponse>
{
    public override void Configure()
    {
        Get("/api/clients/{id:guid}");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new GetCustomerQuery(Route<Guid>("id")), ct);
        await this.SendResultAsync(result, CustomerResponse.FromModel, ct);
    }
}
