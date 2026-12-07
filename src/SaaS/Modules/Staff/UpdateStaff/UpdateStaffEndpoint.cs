using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Staff.UpdateStaff;

public sealed class UpdateStaffEndpoint(IMediator mediator) : Endpoint<UpdateStaffRequest, StaffProfileResponse>
{
    public override void Configure()
    {
        Put("/api/staff/{id:guid}");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(UpdateStaffRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new UpdateStaffCommand(Route<Guid>("id"), request.ExpectedVersion,
            new(request.FullName, request.Email, request.Phone, request.AvatarColor, request.Title)), ct);
        await this.SendResultAsync(result, StaffProfileResponse.FromProfile, ct);
    }
}
