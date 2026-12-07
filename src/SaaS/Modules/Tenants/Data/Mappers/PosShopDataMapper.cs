using SaaS.Modules.Tenants.Data.Entities;

namespace SaaS.Modules.Tenants.Data.Mappers;

internal static class PosShopDataMapper
{
    public static PosShop ToModel(PosShopEntity shop) =>
        new(shop.TenantId, shop.LocationId, shop.LocationName, shop.RegisterId, shop.RegisterName, shop.PricesIncludeTax);
}
