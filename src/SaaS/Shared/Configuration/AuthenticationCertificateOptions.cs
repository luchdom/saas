namespace SaaS.Shared.Configuration;

public sealed class AuthenticationCertificateOptions
{
    public string Path { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;
}
