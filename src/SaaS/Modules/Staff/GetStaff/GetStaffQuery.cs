using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Staff.GetStaff;

public sealed record GetStaffQuery(Guid Id) : IRequest<Result<StaffProfile>>;
