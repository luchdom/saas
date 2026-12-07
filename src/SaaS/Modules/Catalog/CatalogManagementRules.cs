using Ardalis.Result;

namespace SaaS.Modules.Catalog;

internal static class CatalogManagementRules
{
    internal const int MaximumTaxNameLength = 80;

    internal static ValidationError Invalid(string field, string message) =>
        new() { Identifier = field, ErrorMessage = message };

    internal static bool TryManagedType(string? value, out CatalogItemType type) =>
        CatalogItemTypeParser.TryParse(value, out type) && type is CatalogItemType.Product or CatalogItemType.Service;

    internal static IReadOnlyList<ValidationError> Validate(CatalogItemInput input)
    {
        var errors = new List<ValidationError>();
        if (!TryManagedType(input.Type, out var type))
            errors.Add(Invalid("type", "Select Products or Services."));
        if (!IsName(input.Name, CatalogItemRules.MaximumNameLength))
            errors.Add(Invalid("name", "Enter a name with no more than 160 characters."));
        if (input.Price is null or < 0m or > CatalogItemRules.MaximumDisplayAmount ||
            input.Price is { } price && decimal.Round(price, 2) != price)
            errors.Add(Invalid("price", "Enter a BRL price from 0 to 1,000,000 with at most 2 decimal places."));
        if (input.TaxRateId is null || input.TaxRateId == Guid.Empty)
            errors.Add(Invalid("taxRateId", "Choose a tax rate."));
        if (!string.IsNullOrWhiteSpace(input.Brand) && !IsName(input.Brand, 160))
            errors.Add(Invalid("brand", "Enter a brand with no more than 160 characters."));
        if (input.StockQuantity < 0 || type == CatalogItemType.Service && input.StockQuantity is not null)
            errors.Add(Invalid("stockQuantity", "Stock must be a nonnegative whole number for a product."));
        if (type == CatalogItemType.Service && input.DurationMinutes is null or <= 0 ||
            type == CatalogItemType.Product && input.DurationMinutes is not null)
            errors.Add(Invalid("durationMinutes", "Enter a positive duration in minutes for a service."));
        if (input.Icon is not (null or "product" or "gift" or "service" or "bottle" or "brush" or "sparkles" or "scissors"))
            errors.Add(Invalid("icon", "Choose a supported icon."));
        if (input.TileColor is not (null or "#e0f2fe" or "#fce7f3" or "#fef3c7" or "#dbeafe" or "#dcfce7" or
            "#ede9fe" or "#e2e8f0" or "#f3e8ff" or "#fee2e2" or "#fbbf24"))
            errors.Add(Invalid("tileColor", "Choose a color from the palette."));
        return errors;
    }

    internal static bool IsName(string? value, int maxLength) =>
        value is not null && value.Trim().Length is > 0 && value.Trim().Length <= maxLength && !value.Any(char.IsControl);

    internal static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
