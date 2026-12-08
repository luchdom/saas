using Ardalis.Result;

namespace SaaS.Modules.Orders.ApplySaleDraft;

internal static class SaleDraftRules
{
    internal const int MaximumLineCount = 200;
    internal const int MaximumQuantity = 999;
    internal const int MaximumParkedCount = 100;
    private const decimal MaximumTipAmount = 1_000_000m;

    internal static ValidationError? Validate(ApplySaleDraftCommand command, out SaleDraftOperation operation)
    {
        operation = default;
        if (command.CommandId == Guid.Empty)
            return Error("commandId", "A command ID is required.");
        if (command.ExpectedVersion is null or < 0)
            return Error("expectedVersion", "A saved register version is required.");
        if (!Enum.TryParse(command.Kind, out operation) || Enum.GetName(operation) != command.Kind)
            return Error("kind", "Choose a supported current sale command.");
        if (command.CatalogItemId == Guid.Empty || command.LineId == Guid.Empty ||
            command.CustomerId == Guid.Empty || command.StaffId == Guid.Empty || command.ParkedTicketId == Guid.Empty)
            return Error("kind", "A supplied selection ID is invalid.");

        return operation switch
        {
            SaleDraftOperation.AddItem when command.CatalogItemId is null =>
                Error("catalogItemId", "Choose a catalog item."),
            SaleDraftOperation.ChangeQuantity when command.LineId is null || command.Delta is not (1 or -1) =>
                Error("delta", "Choose a line and increase or decrease it by one."),
            SaleDraftOperation.RemoveLine or SaleDraftOperation.SetProvider when command.LineId is null =>
                Error("lineId", "Choose a sale line."),
            SaleDraftOperation.Resume or SaleDraftOperation.Discard when command.ParkedTicketId is null =>
                Error("parkedTicketId", "Choose a parked sale."),
            SaleDraftOperation.SetTip => ValidateTip(command.TipMode, command.TipValue),
            _ => null
        };
    }

    internal static Result<T> Invalid<T>(string property, string message) => Result<T>.Invalid(Error(property, message));

    private static ValidationError? ValidateTip(string? mode, decimal? value) => (mode, value) switch
    {
        ("none", null or 0m) => null,
        ("percent", 15m or 18m or 20m or 25m) => null,
        ("amount", >= 0m and <= MaximumTipAmount) when SaleLinePrice.Round(value.Value) == value.Value => null,
        _ => Error("tipValue", "Choose No tip, a listed percentage, or a valid BRL tip amount.")
    };

    private static ValidationError Error(string property, string message) =>
        new() { Identifier = property, ErrorMessage = message };
}
