using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Staff.UpdateStaff;

internal sealed class UpdateStaffHandler(PeopleDirectoryAccess access, IStaffRepository staff)
    : IRequestHandler<UpdateStaffCommand, Result<StaffProfile>>
{
    public async Task<Result<StaffProfile>> Handle(UpdateStaffCommand request, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: true, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<StaffProfile>(actor);

        if (request.ExpectedVersion < 1)
            return Result<StaffProfile>.Invalid(StaffRules.Invalid("expectedVersion", "A valid record version is required."));

        var details = StaffRules.Normalize(request.Details);
        var errors = StaffRules.Validate(details);
        if (errors.Count > 0)
            return Result<StaffProfile>.Invalid(errors);

        return await staff.UpdateAsync(actor.Value, request.Id, request.ExpectedVersion, details, cancellationToken);
    }
}
