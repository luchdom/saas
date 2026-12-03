using SaaS.Modules.Catalog.Data.Entities;

namespace SaaS.Modules.Catalog.Data.Mappers;

public static class CatalogItemDataMapper
{
    public static CatalogItem ToModel(CatalogItemEntity entity) => new(
        entity.Id, entity.TenantId,
        CatalogItemTypeParser.ParseRequired(entity.Type),
        entity.Name, entity.Description, entity.DisplayAmount, entity.Currency, entity.ImageUrl, entity.Metadata,
        entity.IsAvailable, entity.IsActive, entity.CreatedAtUtc, entity.UpdatedAtUtc);

    public static CatalogItemEntity ToEntity(CatalogItem item)
    {
        CatalogItemRules.EnsureValid(item);
        return new CatalogItemEntity
        {
            Id = item.Id, TenantId = item.TenantId, Type = item.Type.ToString(), Name = item.Name,
            Description = item.Description, DisplayAmount = item.DisplayAmount, Currency = item.Currency,
            ImageUrl = item.ImageUrl, Metadata = item.Metadata, IsAvailable = item.IsAvailable, IsActive = item.IsActive,
            SearchText = CatalogSearchNormalizer.Normalize($"{item.Name} {item.Description} {item.Metadata}"),
            SearchName = CatalogSearchNormalizer.Normalize(item.Name),
            CreatedAtUtc = item.CreatedAtUtc, UpdatedAtUtc = item.UpdatedAtUtc
        };
    }

    public static void Apply(CatalogItemEntity entity, CatalogItem item)
    {
        CatalogItemRules.EnsureValid(item);
        entity.Type = item.Type.ToString(); entity.Name = item.Name; entity.Description = item.Description;
        entity.DisplayAmount = item.DisplayAmount; entity.Currency = item.Currency; entity.ImageUrl = item.ImageUrl;
        entity.Metadata = item.Metadata; entity.IsAvailable = item.IsAvailable; entity.IsActive = item.IsActive;
        entity.SearchText = CatalogSearchNormalizer.Normalize($"{item.Name} {item.Description} {item.Metadata}");
        entity.SearchName = CatalogSearchNormalizer.Normalize(item.Name);
        entity.UpdatedAtUtc = item.UpdatedAtUtc;
    }
}
