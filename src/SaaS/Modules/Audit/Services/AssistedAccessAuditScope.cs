namespace SaaS.Modules.Audit.Services;

public sealed record AssistedAccessAuditScope(string? ActorUserId, Guid? TenantId, bool IsOperator);
