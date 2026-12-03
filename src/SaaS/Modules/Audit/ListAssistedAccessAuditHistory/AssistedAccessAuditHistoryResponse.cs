namespace SaaS.Modules.Audit.ListAssistedAccessAuditHistory;

public sealed record AssistedAccessAuditHistoryResponse(
    IReadOnlyList<AssistedAccessAuditHistoryItemResponse> Items,
    IReadOnlyList<AssistedAccessAuditFilterOption> Actors,
    IReadOnlyList<AssistedAccessAuditFilterOption> Targets,
    IReadOnlyList<AssistedAccessAuditFilterOption> Tenants,
    int Page,
    int PageSize,
    int TotalCount,
    int? PreviousPage,
    int? NextPage,
    DateTimeOffset SnapshotUtc,
    bool ActorScopeFixed);
