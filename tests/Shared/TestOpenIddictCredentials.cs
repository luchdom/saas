using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace SaaS.Testing;

internal sealed class TestOpenIddictCredentials : IDisposable
{
    internal const string Password = "Disposable-OpenIddict-9!";
    private readonly string directoryPath = Path.Combine(
        Path.GetTempPath(),
        $"saas-openiddict-{Guid.NewGuid():N}");

    private TestOpenIddictCredentials()
    {
        Directory.CreateDirectory(directoryPath);
        SigningPath = WriteCertificate(
            "signing.pfx",
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(7),
            includePrivateKey: true,
            out var signingThumbprint);
        SigningThumbprint = signingThumbprint;
        EncryptionPath = WriteCertificate(
            "encryption.pfx",
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(7),
            includePrivateKey: true,
            out var encryptionThumbprint);
        EncryptionThumbprint = encryptionThumbprint;
    }

    internal string SigningPath { get; }
    internal string SigningThumbprint { get; }
    internal string EncryptionPath { get; }
    internal string EncryptionThumbprint { get; }

    internal static TestOpenIddictCredentials Create() => new();

    internal void Apply(IDictionary<string, string?> values)
    {
        values["Authentication:SigningCertificate:Path"] = SigningPath;
        values["Authentication:SigningCertificate:Password"] = Password;
        values["Authentication:EncryptionCertificate:Path"] = EncryptionPath;
        values["Authentication:EncryptionCertificate:Password"] = Password;
    }

    internal string WriteCertificate(
        string fileName,
        DateTimeOffset notBefore,
        DateTimeOffset notAfter,
        bool includePrivateKey,
        out string thumbprint,
        X509KeyUsageFlags keyUsage = X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment)
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            $"CN={Path.GetFileNameWithoutExtension(fileName)}",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(keyUsage, critical: true));

        using var certificate = request.CreateSelfSigned(notBefore, notAfter);
        thumbprint = certificate.Thumbprint;
        var path = Path.Combine(directoryPath, fileName);
        if (includePrivateKey)
        {
            File.WriteAllBytes(path, certificate.Export(X509ContentType.Pkcs12, Password));
        }
        else
        {
            using var publicCertificate = X509CertificateLoader.LoadCertificate(certificate.Export(X509ContentType.Cert));
            File.WriteAllBytes(path, publicCertificate.Export(X509ContentType.Pkcs12, Password));
        }

        return path;
    }

    internal string WriteMalformed(string fileName)
    {
        var path = Path.Combine(directoryPath, fileName);
        File.WriteAllText(path, "not a PFX");
        return path;
    }

    internal string MissingPath(string fileName) => Path.Combine(directoryPath, fileName);

    public void Dispose()
    {
        if (Directory.Exists(directoryPath))
        {
            Directory.Delete(directoryPath, recursive: true);
        }
    }
}
