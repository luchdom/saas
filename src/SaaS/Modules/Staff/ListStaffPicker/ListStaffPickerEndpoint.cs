using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Staff.ListStaffPicker;

public sealed class ListStaffPickerEndpoint(IMediator mediator) : Endpoint<ListStaffPickerRequest, ListStaffPickerResponse>
{
    public override void Configure()
    {
        Get("/api/staff/picker");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(ListStaffPickerRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new ListStaffPickerQuery(request.Search, request.Page, request.PageSize), ct);
        await this.SendResultAsync(result, ListStaffPickerResponse.FromPage, ct);
    }
}
