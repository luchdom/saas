namespace SaaS.Modules.Auth.StartAssistedAccess;

public sealed record StartAssistedAccessRequest(
    Guid TenantId,
    string TargetUserId,
    string Reason,
    int? DurationMinutes);
