using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Staff.UpdateStaff;

public sealed record UpdateStaffCommand(Guid Id, long ExpectedVersion, StaffDetails Details) : IRequest<Result<StaffProfile>>
{
    public override string ToString() => nameof(UpdateStaffCommand);
}
