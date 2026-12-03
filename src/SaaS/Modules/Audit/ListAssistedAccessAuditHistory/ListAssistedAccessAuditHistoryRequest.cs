namespace SaaS.Modules.Audit.ListAssistedAccessAuditHistory;

public sealed record ListAssistedAccessAuditHistoryRequest
{
    public DateTimeOffset? FromUtc { get; init; }
    public DateTimeOffset? ToUtc { get; init; }
    public DateTimeOffset? SnapshotUtc { get; init; }
    public string? Outcome { get; init; }
    public Guid? ActorKey { get; init; }
    public Guid? TargetKey { get; init; }
    public Guid? TenantKey { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
}
