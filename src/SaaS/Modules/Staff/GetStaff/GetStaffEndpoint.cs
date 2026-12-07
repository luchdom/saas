using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Staff.GetStaff;

public sealed class GetStaffEndpoint(IMediator mediator) : EndpointWithoutRequest<StaffProfileResponse>
{
    public override void Configure()
    {
        Get("/api/staff/{id:guid}");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new GetStaffQuery(Route<Guid>("id")), ct);
        await this.SendResultAsync(result, StaffProfileResponse.FromProfile, ct);
    }
}
