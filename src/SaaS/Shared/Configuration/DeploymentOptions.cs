namespace SaaS.Shared.Configuration;

public sealed class DeploymentOptions
{
    public const string SectionName = "Deployment";

    public string? TrustedProxyAddress { get; init; }

    public string? DataProtectionKeysPath { get; init; }
}
