using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Staff.GetStaffPicker;

public sealed record GetStaffPickerQuery(Guid Id) : IRequest<Result<StaffPickerEntry>>;
