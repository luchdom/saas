using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Staff.CreateStaff;

public sealed record CreateStaffCommand(Guid RequestId, StaffDetails Details) : IRequest<Result<StaffProfile>>
{
    public override string ToString() => nameof(CreateStaffCommand);
}
