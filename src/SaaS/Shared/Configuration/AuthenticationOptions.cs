using System.ComponentModel.DataAnnotations;

namespace SaaS.Shared.Configuration;

public sealed class AuthenticationOptions
{
    public const string SectionName = "Authentication";
    public const int AssistedAccessHardMaximumMinutes = 30;

    [Required]
    public string Issuer { get; init; } = "http://127.0.0.1:5078/";

    [Required]
    public string WebClientId { get; init; } = "saas-web";

    [Required]
    public string WebClientPublicUri { get; init; } = "http://127.0.0.1:3000/";

    [Required]
    public string[] WebClientRedirectUris { get; init; } = ["http://127.0.0.1:3000/auth/callback"];

    public string[] WebClientPostLogoutRedirectUris { get; init; } = ["http://127.0.0.1:3000/"];

    public int VerificationEmailResendCooldownSeconds { get; init; } = 300;

    public int VerificationEmailDeliveryPollMilliseconds { get; init; } = 1000;

    public int VerificationEmailDeliveryRetrySeconds { get; init; } = 60;

    public int AssistedAccessDefaultMinutes { get; init; } = 10;

    public int AssistedAccessMaximumMinutes { get; init; } = 15;

    public AuthenticationCertificateOptions SigningCertificate { get; init; } = new();

    public AuthenticationCertificateOptions EncryptionCertificate { get; init; } = new();

    public static bool HasValidIssuer(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var issuer) &&
        (issuer.Scheme == Uri.UriSchemeHttps || issuer.Scheme == Uri.UriSchemeHttp) &&
        string.IsNullOrEmpty(issuer.UserInfo) &&
        string.IsNullOrEmpty(issuer.Query) &&
        string.IsNullOrEmpty(issuer.Fragment);

    public static bool HasValidWebClientPostLogoutRedirectUri(string? value) =>
        HasValidIssuer(value);

    public static bool HasValidWebClientPublicUri(string? value) =>
        HasValidIssuer(value);
}
