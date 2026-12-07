using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Customers.ListCustomers;

public sealed class ListCustomersEndpoint(IMediator mediator) : Endpoint<ListCustomersRequest, ListCustomersResponse>
{
    public override void Configure()
    {
        Get("/api/clients");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(ListCustomersRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new ListCustomersQuery(request.Search, request.Page, request.PageSize), ct);
        await this.SendResultAsync(result, ListCustomersResponse.FromPage, ct);
    }
}
