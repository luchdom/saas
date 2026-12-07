using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Customers.ListCustomerPicker;

public sealed class ListCustomerPickerEndpoint(IMediator mediator) : Endpoint<ListCustomerPickerRequest, ListCustomerPickerResponse>
{
    public override void Configure()
    {
        Get("/api/clients/picker");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(ListCustomerPickerRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new ListCustomerPickerQuery(request.Search, request.Page, request.PageSize), ct);
        await this.SendResultAsync(result, ListCustomerPickerResponse.FromPage, ct);
    }
}
