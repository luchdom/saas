namespace SaaS.Infrastructure.Tenancy;

internal sealed record PersonDirectoryActor(Guid TenantId, string UserId, string CorrelationId);
