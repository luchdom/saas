using SaaS.Modules.Audit.ListAssistedAccessAuditHistory;

namespace SaaS.Modules.Audit.GetAssistedAccessAuditHistoryDetail;

public sealed record AssistedAccessAuditHistoryDetailResponse(
    Guid RecordId,
    AssistedAccessAuditIdentityResponse Actor,
    AssistedAccessAuditIdentityResponse Effective,
    AssistedAccessAuditTenantResponse Tenant,
    string Outcome,
    string Reason,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? CompletedAtUtc,
    IReadOnlyList<AssistedAccessAuditTimelineResponse> Timeline);
