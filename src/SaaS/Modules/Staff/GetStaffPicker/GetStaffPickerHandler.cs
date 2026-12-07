using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Staff.GetStaffPicker;

internal sealed class GetStaffPickerHandler(PeopleDirectoryAccess access, IStaffRepository staff)
    : IRequestHandler<GetStaffPickerQuery, Result<StaffPickerEntry>>
{
    public async Task<Result<StaffPickerEntry>> Handle(GetStaffPickerQuery request, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: false, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<StaffPickerEntry>(actor);

        var entry = await staff.GetPickerAsync(actor.Value.TenantId, request.Id, cancellationToken);
        return entry is null ? Result<StaffPickerEntry>.NotFound() : Result<StaffPickerEntry>.Success(entry);
    }
}
