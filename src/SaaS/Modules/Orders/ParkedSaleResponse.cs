namespace SaaS.Modules.Orders;

public sealed record ParkedSaleResponse(
    Guid Id,
    long TicketNumber,
    DateTimeOffset ParkedAtUtc,
    string? CustomerName,
    int UnitCount,
    decimal Total,
    IReadOnlyList<string> ItemNames)
{
    internal static ParkedSaleResponse FromDraft(SaleDraft draft) =>
        new(draft.Id, draft.TicketNumber,
            draft.ParkedAtUtc ?? throw new InvalidOperationException("A parked ticket needs a timestamp."),
            draft.Customer?.FullName, draft.UnitCount, draft.Total,
            draft.Lines.Select(line => line.Name).Distinct(StringComparer.Ordinal).Take(3).ToArray());
}
