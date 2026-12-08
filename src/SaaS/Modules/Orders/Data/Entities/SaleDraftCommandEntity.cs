namespace SaaS.Modules.Orders.Data.Entities;

internal sealed class SaleDraftCommandEntity
{
    public Guid TenantId { get; init; }
    public Guid RegisterId { get; init; }
    public Guid CommandId { get; init; }
    public string ActorUserId { get; init; } = null!;
    public byte[] Fingerprint { get; init; } = null!;
    public long AppliedVersion { get; init; }
}
