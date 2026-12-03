namespace SaaS.Modules.Catalog;

/// <summary>Defines the only catalog-type spellings accepted at process and persistence boundaries.</summary>
public static class CatalogItemTypeParser
{
    public static bool TryParse(string? value, out CatalogItemType type)
    {
        if (string.Equals(value, "Product", StringComparison.OrdinalIgnoreCase)) { type = CatalogItemType.Product; return true; }
        if (string.Equals(value, "Service", StringComparison.OrdinalIgnoreCase)) { type = CatalogItemType.Service; return true; }
        if (string.Equals(value, "Contract", StringComparison.OrdinalIgnoreCase)) { type = CatalogItemType.Contract; return true; }
        if (string.Equals(value, "GiftCard", StringComparison.OrdinalIgnoreCase)) { type = CatalogItemType.GiftCard; return true; }
        type = default;
        return false;
    }

    public static CatalogItemType ParseRequired(string? value) => TryParse(value, out var type)
        ? type
        : throw new InvalidOperationException("Persisted catalog item type is unsupported.");
}
