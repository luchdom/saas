using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Staff.ListStaff;

public sealed class ListStaffEndpoint(IMediator mediator) : Endpoint<ListStaffRequest, ListStaffResponse>
{
    public override void Configure()
    {
        Get("/api/staff");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(ListStaffRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new ListStaffQuery(request.Search, request.Page, request.PageSize), ct);
        await this.SendResultAsync(result, ListStaffResponse.FromPage, ct);
    }
}
