using Ardalis.Result;
using Microsoft.Extensions.Options;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Audit;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;
using SaaS.Shared.Configuration;

namespace SaaS.Modules.Auth.Services;

public sealed class AssistedAccessService(
    IPlatformAccessAccessor platformAccessAccessor,
    IAssistedAccessContextActivator contextActivator,
    IPlatformAuthorizationService platformAuthorizationService,
    IAuthAccountReader accountReader,
    ITenantRepository tenantRepository,
    IMembershipRepository membershipRepository,
    IAssistedAccessAuditStore auditStore,
    IOptions<AuthenticationOptions> authenticationOptions,
    TimeProvider timeProvider,
    IHttpContextAccessor httpContextAccessor) : IAssistedAccessService
{
    public async Task<Result<PlatformAccessContext>> ValidateActorAsync(CancellationToken cancellationToken)
    {
        var current = platformAccessAccessor.Current;
        if (current is null)
        {
            return Result<PlatformAccessContext>.Unauthorized();
        }

        if (current.IsAssisted || current.ActorUserId != current.EffectiveUserId ||
            !await IsActiveAuthorizedActorAsync(current, cancellationToken))
        {
            return Result<PlatformAccessContext>.Forbidden();
        }

        return Result<PlatformAccessContext>.Success(current);
    }

    public async Task<Result<AssistedAccessSession>> StartAsync(
        Guid tenantId,
        string effectiveUserId,
        string reason,
        int? durationMinutes,
        CancellationToken cancellationToken)
    {
        var current = platformAccessAccessor.Current;
        if (current is null)
        {
            return Result<AssistedAccessSession>.Unauthorized();
        }

        var targetUserId = effectiveUserId?.Trim();
        if (tenantId == Guid.Empty || !AuditEvent.IsSafeInternalUserId(targetUserId) ||
            !AuditEvent.TryNormalizeAssistedAccessReason(reason, out var normalizedReason))
        {
            return InvalidSession("A tenant, target user, and safe single-line reason are required.");
        }

        var targetAccount = await accountReader.GetByIdAsync(targetUserId!, cancellationToken);
        if (targetAccount is null)
        {
            return Result<AssistedAccessSession>.Forbidden();
        }

        var options = authenticationOptions.Value;
        var minutes = durationMinutes ?? options.AssistedAccessDefaultMinutes;
        if (minutes < 1 || minutes > options.AssistedAccessMaximumMinutes)
        {
            return InvalidSession($"Duration must be between 1 and {options.AssistedAccessMaximumMinutes} minutes.");
        }

        var now = timeProvider.GetUtcNow();
        var requested = new AssistedAccessSession(
            Guid.NewGuid(),
            current.ActorUserId,
            targetAccount.User.Id,
            tenantId,
            normalizedReason,
            now,
            now.AddMinutes(minutes),
            null,
            AssistedAccessStatus.Active);

        return await auditStore.SerializeStartAsync(
            current.ActorUserId,
            async token =>
            {
                var existingId = await auditStore.GetActiveSessionIdAsync(current.ActorUserId, token);
                if (existingId.HasValue)
                {
                    var existing = ToSession(await auditStore.GetAsync(existingId.Value, token));
                    if (existing is not null && existing.ExpiresAtUtc <= now)
                    {
                        await auditStore.TryWriteTerminalAsync(
                            CreateEvent(existing, AuditActions.AssistedAccessExpired, AuditOutcome.Succeeded, now), token);
                        existingId = await auditStore.GetActiveSessionIdAsync(current.ActorUserId, token);
                    }
                }

                await auditStore.WriteAsync(
                    CreateEvent(requested, AuditActions.AssistedAccessRequested, AuditOutcome.Succeeded, now), token);

                var eligible = existingId is null &&
                    !current.IsAssisted &&
                    current.ActorUserId == current.EffectiveUserId &&
                    platformAuthorizationService.HasAccess(current, PlatformAccessRequirement.StartAssistedAccess) &&
                    await IsEligibleAsync(requested, current, token);

                if (!eligible)
                {
                    await auditStore.WriteAsync(
                        CreateEvent(requested, AuditActions.AssistedAccessDenied, AuditOutcome.Denied, now), token);
                    return Result<AssistedAccessSession>.Forbidden();
                }

                await auditStore.WriteAsync(
                    CreateEvent(requested, AuditActions.AssistedAccessStarted, AuditOutcome.Succeeded, now), token);
                return Result<AssistedAccessSession>.Success(requested);
            },
            cancellationToken);
    }

    public Task<Result<PlatformAccessContext>> ResolveAsync(
        Guid sessionId,
        CancellationToken cancellationToken) =>
        auditStore.SerializeSessionAsync(
            sessionId,
            token => ResolveCoreAsync(sessionId, token),
            cancellationToken);

    private async Task<Result<PlatformAccessContext>> ResolveCoreAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var current = platformAccessAccessor.Current;
        var session = ToSession(await auditStore.GetAsync(sessionId, cancellationToken));
        if (current is null || session is null || session.Status is not AssistedAccessStatus.Active ||
            current.ActorUserId != session.ActorUserId ||
            current.IsAssisted && current.AssistedAccessSessionId != sessionId)
        {
            return Result<PlatformAccessContext>.Forbidden();
        }

        var now = timeProvider.GetUtcNow();
        if (session.ExpiresAtUtc <= now)
        {
            await auditStore.TryWriteTerminalAsync(
                CreateEvent(session, AuditActions.AssistedAccessExpired, AuditOutcome.Succeeded, now), cancellationToken);
            return Result<PlatformAccessContext>.Forbidden();
        }

        if (!await IsEligibleAsync(session, current, cancellationToken))
        {
            await auditStore.TryWriteTerminalAsync(
                CreateEvent(session, AuditActions.AssistedAccessDenied, AuditOutcome.Denied, now), cancellationToken);
            return Result<PlatformAccessContext>.Forbidden();
        }

        var context = new PlatformAccessContext(
            session.ActorUserId,
            session.EffectiveUserId,
            current.ActorRole,
            PlatformRole.User,
            session.Id,
            session.TenantId);
        return contextActivator.TryActivate(context)
            ? Result<PlatformAccessContext>.Success(context)
            : Result<PlatformAccessContext>.Forbidden();
    }

    public Task<Result<AssistedAccessSession>> GetStatusAsync(
        Guid sessionId,
        CancellationToken cancellationToken) =>
        auditStore.SerializeSessionAsync(
            sessionId,
            async token =>
            {
                var resolution = await ResolveCoreAsync(sessionId, token);
                if (!resolution.IsSuccess)
                {
                    return MapSessionFailure(resolution);
                }

                var session = ToSession(await auditStore.GetAsync(sessionId, token));
                return session?.Status is AssistedAccessStatus.Active
                    ? Result<AssistedAccessSession>.Success(session)
                    : Result<AssistedAccessSession>.Forbidden();
            },
            cancellationToken);

    public Task<Result<AssistedAccessSession>> EndAsync(
        Guid sessionId,
        CancellationToken cancellationToken) =>
        auditStore.SerializeSessionAsync(
            sessionId,
            token => EndCoreAsync(sessionId, token),
            cancellationToken);

    private async Task<Result<AssistedAccessSession>> EndCoreAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var current = platformAccessAccessor.Current;
        var session = ToSession(await auditStore.GetAsync(sessionId, cancellationToken));
        if (current is null || session is null || current.ActorUserId != session.ActorUserId)
        {
            return Result<AssistedAccessSession>.Forbidden();
        }

        if (session.Status is AssistedAccessStatus.Ended)
        {
            return Result<AssistedAccessSession>.Success(session);
        }
        if (session.Status is not AssistedAccessStatus.Active)
        {
            return Result<AssistedAccessSession>.Forbidden();
        }

        var now = timeProvider.GetUtcNow();
        var action = session.ExpiresAtUtc <= now
            ? AuditActions.AssistedAccessExpired
            : AuditActions.AssistedAccessEnded;
        var written = await auditStore.TryWriteTerminalAsync(
            CreateEvent(session, action, AuditOutcome.Succeeded, now), cancellationToken);
        var resolved = written
            ? session with
            {
                Status = action == AuditActions.AssistedAccessEnded
                    ? AssistedAccessStatus.Ended
                    : AssistedAccessStatus.Expired,
                EndedAtUtc = now
            }
            : ToSession(await auditStore.GetAsync(sessionId, cancellationToken));

        return resolved?.Status is AssistedAccessStatus.Ended
            ? Result<AssistedAccessSession>.Success(resolved)
            : Result<AssistedAccessSession>.Forbidden();
    }

    private async Task<bool> IsEligibleAsync(
        AssistedAccessSession session,
        PlatformAccessContext current,
        CancellationToken cancellationToken)
    {
        var actor = await accountReader.GetByIdAsync(session.ActorUserId, cancellationToken);
        var target = await accountReader.GetByIdAsync(session.EffectiveUserId, cancellationToken);
        if (!IsActiveAuthorizedActor(actor, current) ||
            target?.PlatformRole is not PlatformRole.User || !target.User.CanSignIn(timeProvider.GetUtcNow()) ||
            current.ActorUserId == session.EffectiveUserId)
        {
            return false;
        }

        var tenant = await tenantRepository.GetByIdAsync(session.TenantId, cancellationToken);
        var membership = await membershipRepository.GetAsync(
            session.TenantId, session.EffectiveUserId, cancellationToken);
        return tenant?.Status is TenantStatus.Active &&
            membership?.Status is MembershipStatus.Active;
    }

    private async Task<bool> IsActiveAuthorizedActorAsync(
        PlatformAccessContext current,
        CancellationToken cancellationToken)
    {
        var actor = await accountReader.GetByIdAsync(current.ActorUserId, cancellationToken);
        return IsActiveAuthorizedActor(actor, current);
    }

    private bool IsActiveAuthorizedActor(AuthAccountAccess? actor, PlatformAccessContext current) =>
        actor?.PlatformRole is PlatformRole actorRole &&
        actor.User.CanSignIn(timeProvider.GetUtcNow()) &&
        actorRole == current.ActorRole &&
        platformAuthorizationService.HasAccess(actorRole, PlatformAccessRequirement.StartAssistedAccess);

    private AuditEvent CreateEvent(
        AssistedAccessSession session,
        string action,
        AuditOutcome outcome,
        DateTimeOffset occurredAtUtc) => new(
            Guid.NewGuid(),
            session.ActorUserId,
            session.EffectiveUserId,
            session.TenantId,
            action,
            outcome,
            httpContextAccessor.HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N"),
            occurredAtUtc,
            session.Id,
            session.Reason,
            session.ExpiresAtUtc);

    private static AssistedAccessSession? ToSession(IReadOnlyList<AuditEvent> events)
    {
        var requested = events.FirstOrDefault(item => item.Action == AuditActions.AssistedAccessRequested);
        if (requested?.AssistedAccessSessionId is not Guid id || requested.ActorUserId is null ||
            requested.TargetUserId is null || requested.TenantId is not Guid tenantId ||
            requested.Reason is null || requested.ExpiresAtUtc is not DateTimeOffset expiresAt ||
            !events.Any(item => item.Action == AuditActions.AssistedAccessStarted) &&
            !events.Any(item => item.Action == AuditActions.AssistedAccessDenied))
        {
            return null;
        }

        var terminal = events.LastOrDefault(item => AuditActions.IsAssistedTerminal(item.Action));
        var status = terminal?.Action switch
        {
            AuditActions.AssistedAccessDenied => AssistedAccessStatus.Denied,
            AuditActions.AssistedAccessExpired => AssistedAccessStatus.Expired,
            AuditActions.AssistedAccessEnded => AssistedAccessStatus.Ended,
            _ => AssistedAccessStatus.Active
        };
        return new AssistedAccessSession(
            id, requested.ActorUserId, requested.TargetUserId, tenantId, requested.Reason,
            requested.OccurredAtUtc, expiresAt, terminal?.OccurredAtUtc, status);
    }

    private static Result<AssistedAccessSession> InvalidSession(string message) =>
        Result<AssistedAccessSession>.Invalid(new ValidationError
        {
            Identifier = "AssistedAccess",
            ErrorMessage = message
        });

    private static Result<AssistedAccessSession> MapSessionFailure(Result<PlatformAccessContext> result) =>
        result.Status switch
        {
            ResultStatus.Unauthorized => Result<AssistedAccessSession>.Unauthorized(),
            ResultStatus.Invalid => Result<AssistedAccessSession>.Invalid(result.ValidationErrors),
            _ => Result<AssistedAccessSession>.Forbidden()
        };
}
