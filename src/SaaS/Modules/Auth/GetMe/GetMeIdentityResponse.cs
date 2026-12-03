namespace SaaS.Modules.Auth.GetMe;

public sealed record GetMeIdentityResponse(
    string UserId,
    string AccountDisplayName,
    string PlatformRole);
