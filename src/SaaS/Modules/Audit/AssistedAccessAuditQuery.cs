namespace SaaS.Modules.Audit;

public sealed record AssistedAccessAuditQuery(
    DateTimeOffset FromUtc, DateTimeOffset ToUtc, DateTimeOffset SnapshotUtc,
    string? ActorUserId, string? TargetUserId, Guid? TenantId,
    AssistedAccessAuditOutcome? Outcome, int Page, int PageSize);
