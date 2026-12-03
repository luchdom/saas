namespace SaaS.Modules.Audit;

public sealed record AssistedAccessAuditSession(
    AuditEvent Requested, IReadOnlyList<AuditEvent> Lifecycle);
