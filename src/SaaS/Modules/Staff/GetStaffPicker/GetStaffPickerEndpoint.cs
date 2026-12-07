using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Staff.GetStaffPicker;

public sealed class GetStaffPickerEndpoint(IMediator mediator) : EndpointWithoutRequest<StaffPickerEntryResponse>
{
    public override void Configure()
    {
        Get("/api/staff/picker/{id:guid}");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new GetStaffPickerQuery(Route<Guid>("id")), ct);
        await this.SendResultAsync(result, StaffPickerEntryResponse.FromEntry, ct);
    }
}
