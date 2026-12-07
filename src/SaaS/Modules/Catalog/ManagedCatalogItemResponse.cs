namespace SaaS.Modules.Catalog;

public sealed record ManagedCatalogItemResponse(
    Guid Id, string Type, string Name, decimal? Price, decimal? PayablePrice, Guid? TaxRateId, string? Brand,
    int? StockQuantity, int? DurationMinutes, string? Icon, string? TileColor, long Version)
{
    internal static ManagedCatalogItemResponse FromModel(CatalogItem item) =>
        new(item.Id, item.Type.ToString(), item.Name, item.DisplayAmount, item.PayablePrice, item.TaxRateId,
            item.Brand, item.StockQuantity, item.DurationMinutes, item.Icon, item.TileColor, item.Version);
}
