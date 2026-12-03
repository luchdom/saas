namespace SaaS.Modules.Auth;

public enum AuthAccountStatus
{
    Pending = 0,
    Active = 1,
    Disabled = 2
}

public sealed record AuthUser(
    string Id,
    string Email,
    string DisplayName,
    AuthAccountStatus Status,
    DateTimeOffset? LockedUntilUtc)
{
    public bool CanSignIn(DateTimeOffset now) =>
        Status == AuthAccountStatus.Active &&
        (LockedUntilUtc is null || LockedUntilUtc <= now);
}

public interface IAuthAccountReader
{
    Task<AuthAccountAccess?> GetByIdAsync(string userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AuthAccountAccess>> ListByIdsAsync(
        IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken);
}
