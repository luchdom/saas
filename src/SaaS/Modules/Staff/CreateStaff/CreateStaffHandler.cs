using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Staff.CreateStaff;

internal sealed class CreateStaffHandler(PeopleDirectoryAccess access, IStaffRepository staff)
    : IRequestHandler<CreateStaffCommand, Result<StaffProfile>>
{
    public async Task<Result<StaffProfile>> Handle(CreateStaffCommand request, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: true, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<StaffProfile>(actor);

        if (request.RequestId == Guid.Empty)
            return Result<StaffProfile>.Invalid(StaffRules.Invalid("requestId", "A create request ID is required."));

        var details = StaffRules.Normalize(request.Details);
        var errors = StaffRules.Validate(details);
        if (errors.Count > 0)
            return Result<StaffProfile>.Invalid(errors);

        return await staff.CreateAsync(actor.Value, request.RequestId, details, cancellationToken);
    }
}
