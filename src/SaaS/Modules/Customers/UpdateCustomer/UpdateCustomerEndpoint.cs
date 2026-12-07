using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Customers.UpdateCustomer;

public sealed class UpdateCustomerEndpoint(IMediator mediator) : Endpoint<UpdateCustomerRequest, CustomerResponse>
{
    public override void Configure()
    {
        Put("/api/clients/{id:guid}");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(UpdateCustomerRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new UpdateCustomerCommand(Route<Guid>("id"), request.ExpectedVersion,
            request.FullName, request.Email, request.Phone, request.AvatarColor, request.Tag), ct);
        await this.SendResultAsync(result, CustomerResponse.FromModel, ct);
    }
}
