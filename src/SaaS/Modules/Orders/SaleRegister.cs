namespace SaaS.Modules.Orders;

internal sealed record SaleRegister(long Version, SaleRegisterState State)
{
    internal static readonly SaleRegister Empty = new(0, new(0, null, []));
}
