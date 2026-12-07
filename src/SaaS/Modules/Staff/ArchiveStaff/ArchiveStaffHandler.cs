using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Staff.ArchiveStaff;

internal sealed class ArchiveStaffHandler(PeopleDirectoryAccess access, IStaffRepository staff)
    : IRequestHandler<ArchiveStaffCommand, Result<StaffProfile>>
{
    public async Task<Result<StaffProfile>> Handle(ArchiveStaffCommand request, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: true, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<StaffProfile>(actor);

        if (request.ExpectedVersion < 1)
            return Result<StaffProfile>.Invalid(StaffRules.Invalid("expectedVersion", "A valid record version is required."));

        return await staff.ArchiveAsync(actor.Value, request.Id, request.ExpectedVersion, cancellationToken);
    }
}
