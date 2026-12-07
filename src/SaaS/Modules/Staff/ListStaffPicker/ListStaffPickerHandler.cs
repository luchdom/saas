using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Staff.ListStaffPicker;

internal sealed class ListStaffPickerHandler(PeopleDirectoryAccess access, IStaffRepository staff)
    : IRequestHandler<ListStaffPickerQuery, Result<StaffPage<StaffPickerEntry>>>
{
    public async Task<Result<StaffPage<StaffPickerEntry>>> Handle(ListStaffPickerQuery request, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: false, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<StaffPage<StaffPickerEntry>>(actor);

        var errors = StaffRules.ValidateList(request.Search, request.Page, request.PageSize);
        if (errors.Count > 0)
            return Result<StaffPage<StaffPickerEntry>>.Invalid(errors);

        var page = await staff.ListPickerAsync(actor.Value.TenantId, request.Search, request.Page, request.PageSize, cancellationToken);
        return Result<StaffPage<StaffPickerEntry>>.Success(page);
    }
}
