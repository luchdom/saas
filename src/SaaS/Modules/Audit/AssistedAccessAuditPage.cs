namespace SaaS.Modules.Audit;

public sealed record AssistedAccessAuditPage(
    IReadOnlyList<AssistedAccessAuditSession> Items, int TotalCount);
