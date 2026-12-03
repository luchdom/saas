using Ardalis.Result;
using SaaS.Infrastructure.Authentication;

namespace SaaS.Modules.Auth;

public enum AssistedAccessStatus
{
    Active = 1,
    Denied = 2,
    Expired = 3,
    Ended = 4
}

public sealed record AssistedAccessSession(
    Guid Id,
    string ActorUserId,
    string EffectiveUserId,
    Guid TenantId,
    string Reason,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? EndedAtUtc,
    AssistedAccessStatus Status);

public interface IAssistedAccessService
{
    Task<Result<PlatformAccessContext>> ValidateActorAsync(CancellationToken cancellationToken);

    Task<Result<AssistedAccessSession>> StartAsync(
        Guid tenantId,
        string effectiveUserId,
        string reason,
        int? durationMinutes,
        CancellationToken cancellationToken);

    Task<Result<PlatformAccessContext>> ResolveAsync(Guid sessionId, CancellationToken cancellationToken);

    Task<Result<AssistedAccessSession>> GetStatusAsync(Guid sessionId, CancellationToken cancellationToken);

    Task<Result<AssistedAccessSession>> EndAsync(Guid sessionId, CancellationToken cancellationToken);
}
