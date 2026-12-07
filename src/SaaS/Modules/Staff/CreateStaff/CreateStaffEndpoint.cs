using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Staff.CreateStaff;

public sealed class CreateStaffEndpoint(IMediator mediator) : Endpoint<CreateStaffRequest, StaffProfileResponse>
{
    public override void Configure()
    {
        Post("/api/staff");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(CreateStaffRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateStaffCommand(request.RequestId,
            new(request.FullName, request.Email, request.Phone, request.AvatarColor, request.Title)), ct);
        await this.SendResultAsync(result, StaffProfileResponse.FromProfile, ct);
    }
}
