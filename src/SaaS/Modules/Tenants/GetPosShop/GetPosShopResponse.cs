namespace SaaS.Modules.Tenants.GetPosShop;

public sealed record GetPosShopResponse(
    Guid LocationId,
    string LocationName,
    Guid RegisterId,
    string RegisterName,
    bool PricesIncludeTax)
{
    public static GetPosShopResponse FromShop(PosShop shop) =>
        new(shop.LocationId, shop.LocationName, shop.RegisterId, shop.RegisterName, shop.PricesIncludeTax);
}
