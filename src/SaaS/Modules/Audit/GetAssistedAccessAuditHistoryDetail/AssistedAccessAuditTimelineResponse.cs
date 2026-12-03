namespace SaaS.Modules.Audit.GetAssistedAccessAuditHistoryDetail;

public sealed record AssistedAccessAuditTimelineResponse(string Event, DateTimeOffset OccurredAtUtc);
