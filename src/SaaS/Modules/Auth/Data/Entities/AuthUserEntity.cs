using Microsoft.AspNetCore.Identity;

namespace SaaS.Modules.Auth.Data.Entities;

public sealed class AuthUserEntity : IdentityUser<string>
{
    public string DisplayName { get; set; } = string.Empty;
    public AuthAccountStatus Status { get; set; } = AuthAccountStatus.Pending;
    public DateTimeOffset? VerificationEmailNextRequestAtUtc { get; set; }

    internal AuthUser ToModel() => new(
        Id,
        Email ?? string.Empty,
        DisplayName,
        Status,
        LockoutEnd);
}
