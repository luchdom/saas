namespace SaaS.Modules.Audit;

public sealed record AssistedAccessAuditFilterSeed(
    Guid Key, string ActorUserId, string TargetUserId, Guid TenantId);
