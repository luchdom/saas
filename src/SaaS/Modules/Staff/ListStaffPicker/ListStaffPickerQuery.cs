using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Staff.ListStaffPicker;

public sealed record ListStaffPickerQuery(string? Search, int Page, int PageSize) : IRequest<Result<StaffPage<StaffPickerEntry>>>
{
    public override string ToString() => nameof(ListStaffPickerQuery);
}
