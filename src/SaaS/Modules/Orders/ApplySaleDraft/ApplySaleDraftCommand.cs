using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Orders.ApplySaleDraft;

internal sealed record ApplySaleDraftCommand(
    Guid CommandId,
    long? ExpectedVersion,
    string? Kind,
    Guid? CatalogItemId,
    Guid? LineId,
    Guid? CustomerId,
    Guid? StaffId,
    Guid? ParkedTicketId,
    int? Delta,
    string? TipMode,
    decimal? TipValue) : IRequest<Result<SaleRegisterView>>
{
    public override string ToString() => nameof(ApplySaleDraftCommand);
}
