using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Staff.ArchiveStaff;

public sealed record ArchiveStaffCommand(Guid Id, long ExpectedVersion) : IRequest<Result<StaffProfile>>;
