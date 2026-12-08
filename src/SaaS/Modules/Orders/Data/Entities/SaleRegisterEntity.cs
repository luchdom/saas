namespace SaaS.Modules.Orders.Data.Entities;

internal sealed class SaleRegisterEntity
{
    public Guid TenantId { get; init; }
    public Guid RegisterId { get; init; }
    public long Version { get; set; }
    public string Snapshot { get; set; } = null!;
}
