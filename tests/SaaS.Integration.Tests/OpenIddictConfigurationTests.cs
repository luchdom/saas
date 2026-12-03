using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Server;
using SaaS.Testing;

namespace SaaS.Integration.Tests;

public sealed class OpenIddictConfigurationTests
{
    [Fact]
    public void Non_development_uses_stable_configured_signing_and_encryption_certificates()
    {
        using var credentials = TestOpenIddictCredentials.Create();
        var values = OpenIddictTestServices.CreateConfigurationValues();
        credentials.Apply(values);
        using var firstProvider = OpenIddictTestServices.CreateProvider("Testing", values);
        using var secondProvider = OpenIddictTestServices.CreateProvider("Testing", values);

        AssertConfiguredCertificates(firstProvider, credentials);
        AssertConfiguredCertificates(secondProvider, credentials);
    }

    public static TheoryData<string, string> InvalidCredentialCases => new()
    {
        { "EncryptionCertificate", "missing-path" },
        { "EncryptionCertificate", "missing-password" },
        { "EncryptionCertificate", "missing-file" },
        { "EncryptionCertificate", "malformed" },
        { "EncryptionCertificate", "wrong-password" },
        { "EncryptionCertificate", "not-yet-valid" },
        { "EncryptionCertificate", "expired" },
        { "EncryptionCertificate", "public-only" },
        { "EncryptionCertificate", "wrong-key-usage" },
        { "SigningCertificate", "missing-path" },
        { "SigningCertificate", "missing-password" },
        { "SigningCertificate", "missing-file" },
        { "SigningCertificate", "malformed" },
        { "SigningCertificate", "wrong-password" },
        { "SigningCertificate", "not-yet-valid" },
        { "SigningCertificate", "expired" },
        { "SigningCertificate", "public-only" },
        { "SigningCertificate", "wrong-key-usage" }
    };

    [Theory]
    [MemberData(nameof(InvalidCredentialCases))]
    public void Non_development_rejects_invalid_certificate_configuration_without_disclosing_values(
        string certificateName,
        string failure)
    {
        using var credentials = TestOpenIddictCredentials.Create();
        var values = OpenIddictTestServices.CreateConfigurationValues();
        credentials.Apply(values);
        ConfigureFailure(values, credentials, certificateName, failure);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            OpenIddictTestServices.CreateProvider("Testing", values));

        Assert.Contains($"Authentication:{certificateName}", exception.Message);
        Assert.DoesNotContain(TestOpenIddictCredentials.Password, exception.ToString());
        Assert.DoesNotContain(credentials.SigningPath, exception.ToString());
        Assert.DoesNotContain(credentials.EncryptionPath, exception.ToString());
        Assert.Null(exception.InnerException);
    }

    private static void ConfigureFailure(
        IDictionary<string, string?> values,
        TestOpenIddictCredentials credentials,
        string certificateName,
        string failure)
    {
        var prefix = $"Authentication:{certificateName}";
        values[$"{prefix}:Path"] = failure switch
        {
            "missing-path" => string.Empty,
            "missing-file" => credentials.MissingPath($"{certificateName}-missing.pfx"),
            "malformed" => credentials.WriteMalformed($"{certificateName}-malformed.pfx"),
            "not-yet-valid" => credentials.WriteCertificate(
                $"{certificateName}-future.pfx",
                DateTimeOffset.UtcNow.AddDays(1),
                DateTimeOffset.UtcNow.AddDays(2),
                includePrivateKey: true,
                out _),
            "expired" => credentials.WriteCertificate(
                $"{certificateName}-expired.pfx",
                DateTimeOffset.UtcNow.AddDays(-2),
                DateTimeOffset.UtcNow.AddDays(-1),
                includePrivateKey: true,
                out _),
            "public-only" => credentials.WriteCertificate(
                $"{certificateName}-public.pfx",
                DateTimeOffset.UtcNow.AddDays(-1),
                DateTimeOffset.UtcNow.AddDays(1),
                includePrivateKey: false,
                out _),
            "wrong-key-usage" => credentials.WriteCertificate(
                $"{certificateName}-wrong-usage.pfx",
                DateTimeOffset.UtcNow.AddDays(-1),
                DateTimeOffset.UtcNow.AddDays(1),
                includePrivateKey: true,
                out _,
                certificateName == "SigningCertificate"
                    ? X509KeyUsageFlags.KeyEncipherment
                    : X509KeyUsageFlags.DigitalSignature),
            _ => values[$"{prefix}:Path"]
        };
        if (failure is "missing-password")
        {
            values[$"{prefix}:Password"] = string.Empty;
        }
        else if (failure is "wrong-password")
        {
            values[$"{prefix}:Password"] = "Wrong-Password-9!";
        }
    }

    private static void AssertConfiguredCertificates(
        IServiceProvider provider,
        TestOpenIddictCredentials credentials)
    {
        var server = provider.GetRequiredService<IOptionsMonitor<OpenIddictServerOptions>>().CurrentValue;
        Assert.Contains(server.SigningCredentials, candidate =>
            candidate.Key is X509SecurityKey key && key.Certificate.Thumbprint == credentials.SigningThumbprint);
        Assert.Contains(server.EncryptionCredentials, candidate =>
            candidate.Key is X509SecurityKey key && key.Certificate.Thumbprint == credentials.EncryptionThumbprint);
    }
}
