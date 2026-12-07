using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Staff.ListStaff;

public sealed record ListStaffQuery(string? Search, int Page, int PageSize) : IRequest<Result<StaffPage<StaffProfile>>>
{
    public override string ToString() => nameof(ListStaffQuery);
}
