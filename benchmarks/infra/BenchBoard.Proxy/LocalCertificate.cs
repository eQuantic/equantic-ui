using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace BenchBoard.Proxy;

/// <summary>
/// The development certificate the proxy serves TLS with: self-signed, made in memory on every start for
/// <c>localhost</c> and <c>*.localhost</c>, so a run touches no system trust store and leaves nothing
/// behind. The harness's browser is told to accept it.
/// </summary>
public static class LocalCertificate
{
    public static X509Certificate2 Create()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=BenchBoard development certificate", key, HashAlgorithmName.SHA256);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        names.AddDnsName("*.localhost");
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, critical: true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], critical: false));
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));

        // Kestrel on some platforms cannot use a key that was never persisted: a round trip through a
        // PFX gives it one that it can.
        return X509CertificateLoader.LoadPkcs12(certificate.Export(X509ContentType.Pfx), null);
    }

    /// <summary>The SHA-256 of the certificate's public key, base64: the form Chromium's SPKI list takes.</summary>
    public static string PublicKeyHash(X509Certificate2 certificate) =>
        Convert.ToBase64String(SHA256.HashData(certificate.PublicKey.ExportSubjectPublicKeyInfo()));
}
