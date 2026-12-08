namespace SaaS.Modules.Orders.ApplySaleDraft;

public sealed record ApplySaleDraftRequest(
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
    decimal? TipValue);
