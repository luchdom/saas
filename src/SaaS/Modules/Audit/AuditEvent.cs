using System.Text.RegularExpressions;

namespace SaaS.Modules.Audit;

public enum AuditOutcome { Succeeded, Denied }

public enum AssistedAccessAuditOutcome { Started, Ended, Expired, Denied }

public sealed record AuditEvent(Guid Id, string? ActorUserId, string? TargetUserId, Guid? TenantId,
    string Action, AuditOutcome Outcome, string CorrelationId, DateTimeOffset OccurredAtUtc,
    Guid? AssistedAccessSessionId = null, string? Reason = null, DateTimeOffset? ExpiresAtUtc = null,
    Guid? TargetMembershipId = null, string? OldRole = null, string? NewRole = null)
{
    public const int UserIdMaximumLength = 128;
    public const int ActionMaximumLength = 100;
    public const int OutcomeMaximumLength = 32;
    public const int CorrelationIdMaximumLength = 128;
    public const int AssistedAccessReasonMinimumLength = 10;
    public const int AssistedAccessReasonMaximumLength = 500;
    public const int MembershipRoleMaximumLength = 20;

    private static readonly Regex SensitiveReasonPattern = new(
        "(?:bearer[\\s:=]+|(?:password|token|secret|api[\\s_-]*key)\\s*[\\\"']?\\s*[:=])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public void Validate()
    {
        if (Id == Guid.Empty || !AuditActions.IsDefined(Action) || Action.Length > ActionMaximumLength ||
            !Enum.IsDefined(Outcome) ||
            string.IsNullOrWhiteSpace(CorrelationId) || CorrelationId.Length > CorrelationIdMaximumLength ||
            OccurredAtUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("Audit ID, bounded action, bounded correlation, and a UTC timestamp are required.");
        if (ActorUserId is not null && !IsSafeInternalUserId(ActorUserId) ||
            TargetUserId is not null && !IsSafeInternalUserId(TargetUserId))
            throw new ArgumentException("Audit user IDs must be null or bounded internal identifiers.");

        if (AuditActions.IsAssistedAccess(Action))
        {
            if (!AssistedAccessSessionId.HasValue || AssistedAccessSessionId == Guid.Empty ||
                string.IsNullOrWhiteSpace(ActorUserId) || string.IsNullOrWhiteSpace(TargetUserId) ||
                !TenantId.HasValue || TenantId == Guid.Empty ||
                !TryNormalizeAssistedAccessReason(Reason, out var normalizedReason) || normalizedReason != Reason ||
                ExpiresAtUtc is null || ExpiresAtUtc.Value.Offset != TimeSpan.Zero)
            {
                throw new ArgumentException("Assisted-access audit events require bounded identities, tenant, reason, session, and UTC expiry.");
            }

            if (TargetMembershipId.HasValue || OldRole is not null || NewRole is not null)
            {
                throw new ArgumentException("Assisted-access audit events cannot contain membership metadata.");
            }
        }
        else if (AuditActions.IsMembership(Action))
        {
            if (string.IsNullOrWhiteSpace(ActorUserId) || !TenantId.HasValue || TenantId == Guid.Empty ||
                AssistedAccessSessionId.HasValue || ExpiresAtUtc.HasValue ||
                Reason is not null && (!TryNormalizeAuditReason(Reason, out var normalizedReason) || normalizedReason != Reason) ||
                OldRole is not null && !IsMembershipRole(OldRole) ||
                NewRole is not null && !IsMembershipRole(NewRole) ||
                Outcome is AuditOutcome.Denied && string.IsNullOrWhiteSpace(Reason))
            {
                throw new ArgumentException("Membership audit events require a real actor, tenant, safe outcome metadata, and no assisted session.");
            }

            if (Outcome is AuditOutcome.Succeeded &&
                (TargetMembershipId is null || TargetMembershipId == Guid.Empty || string.IsNullOrWhiteSpace(TargetUserId) ||
                 Action == AuditActions.MembershipAdded && NewRole is null ||
                 Action == AuditActions.MembershipRoleChanged && (OldRole is null || NewRole is null) ||
                 Action == AuditActions.MembershipDeactivated && OldRole is null))
            {
                throw new ArgumentException("Successful membership audit events require target and role metadata.");
            }
        }
        else if (AssistedAccessSessionId.HasValue || Reason is not null || ExpiresAtUtc.HasValue ||
                 TargetMembershipId.HasValue || OldRole is not null || NewRole is not null)
        {
            throw new ArgumentException("This audit action cannot contain assisted-access or membership metadata.");
        }
    }

    public static bool TryNormalizeAssistedAccessReason(string? value, out string normalized)
    {
        normalized = value?.Trim() ?? string.Empty;
        var candidate = normalized;
        return candidate.Length is >= AssistedAccessReasonMinimumLength and <= AssistedAccessReasonMaximumLength &&
            !candidate.Any(character => char.IsControl(character) || character is '\r' or '\n') &&
            !SensitiveReasonPattern.IsMatch(candidate);
    }

    public static bool TryNormalizeAuditReason(string? value, out string normalized)
    {
        normalized = value?.Trim() ?? string.Empty;
        return normalized.Length is >= 1 and <= AssistedAccessReasonMaximumLength &&
            !normalized.Any(character => char.IsControl(character) || character is '\r' or '\n') &&
            !SensitiveReasonPattern.IsMatch(normalized);
    }

    private static bool IsMembershipRole(string value) =>
        value.Length <= MembershipRoleMaximumLength && value is "Owner" or "Admin" or "Member";

    public static bool IsSafeInternalUserId(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > UserIdMaximumLength || value != value.Trim())
        {
            return false;
        }

        return value.All(character =>
            char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.' or ':' or '@' or '|' or '+');
    }
}

public interface IAuditEventWriter
{
    Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken);

    Task WriteAsync(
        AuditEvent auditEvent,
        SaaS.Shared.Persistence.SharedRelationalTransaction transaction,
        CancellationToken cancellationToken);
}

public interface IAssistedAccessAuditStore
{
    Task<T> SerializeStartAsync<T>(
        string actorUserId,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken);

    Task<T> SerializeSessionAsync<T>(
        Guid sessionId,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken);

    Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken);

    Task<IReadOnlyList<AuditEvent>> GetAsync(Guid sessionId, CancellationToken cancellationToken);

    Task<Guid?> GetActiveSessionIdAsync(string actorUserId, CancellationToken cancellationToken);

    Task<bool> TryWriteTerminalAsync(AuditEvent auditEvent, CancellationToken cancellationToken);

}

public interface IAssistedAccessAuditHistoryStore
{
    Task<IReadOnlyList<AssistedAccessAuditFilterSeed>> GetHistoryFilterSeedsAsync(
        DateTimeOffset fromUtc, DateTimeOffset toUtc, DateTimeOffset snapshotUtc,
        string? actorUserId, Guid? tenantId, CancellationToken cancellationToken);

    Task<AssistedAccessAuditPage> GetHistoryPageAsync(
        AssistedAccessAuditQuery query, CancellationToken cancellationToken);

    Task<AssistedAccessAuditSession?> GetHistoryRecordAsync(
        Guid recordId, string? actorUserId, Guid? tenantId, CancellationToken cancellationToken);
}
