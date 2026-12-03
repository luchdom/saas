namespace SaaS.Modules.Audit.ListAssistedAccessAuditHistory;

public sealed record AssistedAccessAuditHistoryItemResponse(
    Guid RecordId,
    AssistedAccessAuditIdentityResponse Actor,
    AssistedAccessAuditIdentityResponse Effective,
    AssistedAccessAuditTenantResponse Tenant,
    string Outcome,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? CompletedAtUtc);
