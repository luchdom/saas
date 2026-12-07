using SaaS.Modules.Catalog.Data.Entities;

namespace SaaS.Modules.Catalog.Data.Mappers;

public static class CatalogItemDataMapper
{
    public static CatalogItem ToModel(CatalogItemEntity entity) => new(
        entity.Id, entity.TenantId,
        CatalogItemTypeParser.ParseRequired(entity.Type),
        entity.Name, entity.Description, entity.DisplayAmount, entity.Currency, entity.ImageUrl, entity.Metadata,
        entity.IsAvailable, entity.IsActive, entity.CreatedAtUtc, entity.UpdatedAtUtc)
    {
        TaxRateId = entity.TaxRateId,
        TaxRate = entity.TaxRate?.Rate,
        Brand = entity.Brand,
        StockQuantity = entity.StockQuantity,
        DurationMinutes = entity.DurationMinutes,
        Icon = entity.Icon,
        TileColor = entity.TileColor,
        Version = entity.Version
    };

    public static CatalogItemEntity ToEntity(CatalogItem item)
    {
        CatalogItemRules.EnsureValid(item);
        return new CatalogItemEntity
        {
            Id = item.Id, TenantId = item.TenantId, Type = item.Type.ToString(), Name = item.Name,
            Description = item.Description, DisplayAmount = item.DisplayAmount, Currency = item.Currency,
            ImageUrl = item.ImageUrl, Metadata = item.Metadata, IsAvailable = item.IsAvailable, IsActive = item.IsActive,
            SearchText = CatalogSearchNormalizer.Normalize($"{item.Name} {item.Description} {item.Metadata} {item.Brand}"),
            SearchName = CatalogSearchNormalizer.Normalize(item.Name),
            CreatedAtUtc = item.CreatedAtUtc, UpdatedAtUtc = item.UpdatedAtUtc,
            TaxRateId = item.TaxRateId, Brand = item.Brand, StockQuantity = item.StockQuantity,
            DurationMinutes = item.DurationMinutes, Icon = item.Icon, TileColor = item.TileColor, Version = item.Version
        };
    }

    public static void Apply(CatalogItemEntity entity, CatalogItem item)
    {
        CatalogItemRules.EnsureValid(item);
        entity.Type = item.Type.ToString(); entity.Name = item.Name; entity.Description = item.Description;
        entity.DisplayAmount = item.DisplayAmount; entity.Currency = item.Currency; entity.ImageUrl = item.ImageUrl;
        entity.Metadata = item.Metadata; entity.IsAvailable = item.IsAvailable; entity.IsActive = item.IsActive;
        entity.TaxRateId = item.TaxRateId; entity.Brand = item.Brand; entity.StockQuantity = item.StockQuantity;
        entity.DurationMinutes = item.DurationMinutes; entity.Icon = item.Icon; entity.TileColor = item.TileColor;
        entity.SearchText = CatalogSearchNormalizer.Normalize($"{item.Name} {item.Description} {item.Metadata} {item.Brand}");
        entity.SearchName = CatalogSearchNormalizer.Normalize(item.Name);
        entity.UpdatedAtUtc = item.UpdatedAtUtc;
    }
}
