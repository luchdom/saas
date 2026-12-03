using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using SaaS.Shared.Configuration;

namespace SaaS.Infrastructure.Authentication;

internal static class OpenIddictCertificateLoader
{
    internal static X509Certificate2 LoadRequired(
        AuthenticationCertificateOptions options,
        string configurationKey,
        IHostEnvironment environment,
        OpenIddictCertificatePurpose purpose)
    {
        if (string.IsNullOrWhiteSpace(options.Path))
        {
            throw new InvalidOperationException($"{configurationKey}:Path is required outside Development.");
        }

        if (string.IsNullOrWhiteSpace(options.Password))
        {
            throw new InvalidOperationException($"{configurationKey}:Password is required outside Development.");
        }

        string path;
        try
        {
            path = Path.IsPathFullyQualified(options.Path)
                ? Path.GetFullPath(options.Path)
                : Path.GetFullPath(options.Path, environment.ContentRootPath);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new InvalidOperationException($"{configurationKey}:Path is invalid.");
        }

        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"{configurationKey}:Path does not reference a readable PFX file.");
        }

        X509Certificate2 certificate;
        try
        {
            certificate = X509CertificateLoader.LoadPkcs12FromFile(
                path,
                options.Password,
                X509KeyStorageFlags.EphemeralKeySet);
        }
        catch (Exception exception) when (exception is CryptographicException or IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException($"{configurationKey} contains invalid or unreadable PFX credentials.");
        }

        try
        {
            if (!certificate.HasPrivateKey || !HasSupportedPrivateKey(certificate, purpose))
            {
                throw new InvalidOperationException($"{configurationKey} must contain a supported private key.");
            }

            var now = DateTimeOffset.UtcNow;
            if (now < certificate.NotBefore.ToUniversalTime() || now >= certificate.NotAfter.ToUniversalTime())
            {
                throw new InvalidOperationException($"{configurationKey} certificate is not currently valid.");
            }

            return certificate;
        }
        catch
        {
            certificate.Dispose();
            throw;
        }
    }

    private static bool HasSupportedPrivateKey(
        X509Certificate2 certificate,
        OpenIddictCertificatePurpose purpose)
    {
        var keyUsage = certificate.Extensions.OfType<X509KeyUsageExtension>().FirstOrDefault();
        if (keyUsage is not null && !AllowsPurpose(keyUsage.KeyUsages, purpose))
        {
            return false;
        }

        using var rsa = certificate.GetRSAPrivateKey();
        if (rsa is not null)
        {
            return true;
        }

        if (purpose is OpenIddictCertificatePurpose.Signing)
        {
            using var ecdsa = certificate.GetECDsaPrivateKey();
            return ecdsa is not null;
        }

        return false;
    }

    private static bool AllowsPurpose(
        X509KeyUsageFlags keyUsage,
        OpenIddictCertificatePurpose purpose) =>
        purpose is OpenIddictCertificatePurpose.Signing
            ? keyUsage.HasFlag(X509KeyUsageFlags.DigitalSignature)
            : keyUsage.HasFlag(X509KeyUsageFlags.KeyEncipherment);
}

internal enum OpenIddictCertificatePurpose
{
    Signing,
    Encryption
}
