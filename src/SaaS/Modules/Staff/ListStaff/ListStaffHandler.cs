using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Staff.ListStaff;

internal sealed class ListStaffHandler(PeopleDirectoryAccess access, IStaffRepository staff)
    : IRequestHandler<ListStaffQuery, Result<StaffPage<StaffProfile>>>
{
    public async Task<Result<StaffPage<StaffProfile>>> Handle(ListStaffQuery request, CancellationToken cancellationToken)
    {
        var actor = await access.GetRequiredAsync(managerOnly: true, cancellationToken);
        if (!actor.IsSuccess)
            return PeopleDirectoryAccess.Failure<StaffPage<StaffProfile>>(actor);

        var errors = StaffRules.ValidateList(request.Search, request.Page, request.PageSize);
        if (errors.Count > 0)
            return Result<StaffPage<StaffProfile>>.Invalid(errors);

        var page = await staff.ListAsync(actor.Value.TenantId, request.Search, request.Page, request.PageSize, cancellationToken);
        return Result<StaffPage<StaffProfile>>.Success(page);
    }
}
