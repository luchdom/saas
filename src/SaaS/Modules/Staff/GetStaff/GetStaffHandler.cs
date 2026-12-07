using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Staff.GetStaff;

internal sealed class GetStaffHandler(PeopleDirectoryAccess access, IStaffRepository staff)
    : IRequestHandler<GetStaffQuery, Result<StaffProfile>>
{
    public async Task<Result<StaffProfile>> Handle(GetStaffQuery request, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: true, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<StaffProfile>(actor);

        var entry = await staff.GetAsync(actor.Value.TenantId, request.Id, cancellationToken);
        return entry is null ? Result<StaffProfile>.NotFound() : Result<StaffProfile>.Success(entry);
    }
}
