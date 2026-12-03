namespace SaaS.Modules.Catalog;

public static class CatalogItemRules
{
    public const decimal MaximumDisplayAmount = 1_000_000m;
    public const int MaximumNameLength = 160;
    public const int MaximumDescriptionLength = 1000;
    public const int MaximumImageUrlLength = 2048;
    public const int MaximumMetadataLength = 500;

    public static void EnsureValid(CatalogItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var errors = Validate(item);
        if (errors.Count > 0) throw new ArgumentException(errors[0].Message, nameof(item));
    }

    public static IReadOnlyList<CatalogItemValidationError> Validate(CatalogItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var errors = new List<CatalogItemValidationError>();
        if (!Enum.IsDefined(item.Type)) errors.Add(new("type", "Catalog type is unsupported."));
        ValidateRequired(item.Name, "name", MaximumNameLength, errors);
        if (string.IsNullOrEmpty(item.Currency) || item.Currency.Length != 3 || item.Currency.Any(character => character is < 'A' or > 'Z'))
            errors.Add(new("currency", "Currency must be an uppercase three-letter code."));
        ValidateOptional(item.Description, "description", MaximumDescriptionLength, errors);
        ValidateOptional(item.ImageUrl, "imageUrl", MaximumImageUrlLength, errors);
        ValidateOptional(item.Metadata, "metadata", MaximumMetadataLength, errors);
        if (item.DisplayAmount is < 0m or > MaximumDisplayAmount)
            errors.Add(new("displayAmount", "Display amount must be between 0 and 1000000."));
        return errors;
    }

    private static void ValidateRequired(string? value, string field, int maximumLength, List<CatalogItemValidationError> errors)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maximumLength || !string.Equals(value, value.Trim(), StringComparison.Ordinal))
            errors.Add(new(field, $"{field} must be trimmed, non-empty, and no longer than {maximumLength} characters."));
    }

    private static void ValidateOptional(string? value, string field, int maximumLength, List<CatalogItemValidationError> errors)
    {
        if (value is not null && (string.IsNullOrWhiteSpace(value) || value.Length > maximumLength || !string.Equals(value, value.Trim(), StringComparison.Ordinal)))
            errors.Add(new(field, $"{field} must be null or trimmed, non-empty, and no longer than {maximumLength} characters."));
    }
}
