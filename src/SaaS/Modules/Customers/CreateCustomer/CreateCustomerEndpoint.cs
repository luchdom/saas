using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Customers.CreateCustomer;

public sealed class CreateCustomerEndpoint(IMediator mediator) : Endpoint<CreateCustomerRequest, CustomerResponse>
{
    public override void Configure()
    {
        Post("/api/clients");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(CreateCustomerRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateCustomerCommand(request.RequestId,
            request.FullName, request.Email, request.Phone, request.AvatarColor, request.Tag), ct);
        await this.SendResultAsync(result, CustomerResponse.FromModel, ct);
    }
}
