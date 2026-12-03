namespace SaaS.Modules.Audit;

public static class AssistedAccessAuditLifecycle
{
    public static bool TryGetOutcome(
        AssistedAccessAuditSession session,
        out AssistedAccessAuditOutcome outcome,
        out bool revoked)
    {
        outcome = default; revoked = false;
        var root = session.Requested;
        if (root.Action != AuditActions.AssistedAccessRequested ||
            root.AssistedAccessSessionId is not Guid sessionId || root.ActorUserId is null ||
            root.TargetUserId is null || root.TenantId is null || root.Reason is null || root.ExpiresAtUtc is null)
            return false;
        var events = session.Lifecycle;
        if (events.Count(item => item.Action == AuditActions.AssistedAccessRequested) != 1 ||
            events.Any(item => !AuditActions.IsAssistedAccess(item.Action) ||
                item.AssistedAccessSessionId != sessionId || item.ActorUserId != root.ActorUserId ||
                item.TargetUserId != root.TargetUserId || item.TenantId != root.TenantId ||
                item.Reason != root.Reason || item.ExpiresAtUtc != root.ExpiresAtUtc ||
                item.OccurredAtUtc < root.OccurredAtUtc ||
                item.Outcome != (item.Action == AuditActions.AssistedAccessDenied ? AuditOutcome.Denied : AuditOutcome.Succeeded)) ||
            events.GroupBy(item => item.Action).Any(group => group.Count() != 1))
            return false;
        var started = events.Any(item => item.Action == AuditActions.AssistedAccessStarted);
        var denied = events.Any(item => item.Action == AuditActions.AssistedAccessDenied);
        var expired = events.Any(item => item.Action == AuditActions.AssistedAccessExpired);
        var ended = events.Any(item => item.Action == AuditActions.AssistedAccessEnded);
        if (!started && !denied || (expired || ended) && !started || new[] { denied, expired, ended }.Count(value => value) > 1)
            return false;
        revoked = denied && started;
        outcome = denied ? AssistedAccessAuditOutcome.Denied
            : expired ? AssistedAccessAuditOutcome.Expired
            : ended ? AssistedAccessAuditOutcome.Ended
            : AssistedAccessAuditOutcome.Started;
        return true;
    }
}
