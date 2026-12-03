namespace SaaS.Modules.Audit.Data.Entities;

public sealed class AuditEventEntity
{
    public Guid Id { get; set; }
    public string? ActorUserId { get; set; }
    public string? TargetUserId { get; set; }
    public Guid? TenantId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; set; }
    public Guid? AssistedAccessSessionId { get; set; }
    public string? Reason { get; set; }
    public DateTimeOffset? ExpiresAtUtc { get; set; }
    public Guid? TargetMembershipId { get; set; }
    public string? OldRole { get; set; }
    public string? NewRole { get; set; }
}
