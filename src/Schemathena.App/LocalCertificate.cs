using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Schemathena.App;

/// <summary>
/// Certificat HTTPS utilisé quand la configuration n'en donne pas : celui de développement de .NET s'il existe, sinon un certificat
/// auto-signé, créé une fois dans le dossier des données. Il chiffre, mais le navigateur demande de confirmer la première visite.
/// </summary>
public static class LocalCertificate
{
    private const string ServerAuthentication = "1.3.6.1.5.5.7.3.1";
    private const string DevelopmentOid = "1.3.6.1.4.1.311.84.1.1";   // marque des certificats de « dotnet dev-certs »
    private static readonly TimeSpan Validity = TimeSpan.FromDays(365), RenewBefore = TimeSpan.FromDays(30);

    /// <summary>Certificat à donner à Kestrel ; null si la configuration s'en occupe (Kestrel:Certificates:Default).</summary>
    public static X509Certificate2? Find(IConfiguration configuration, string folder) =>
        configuration.GetSection("Kestrel:Certificates:Default").Exists() ? null : Development() ?? LoadOrCreate(folder);

    private static X509Certificate2? Development()
    {
        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        try { store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly); }
        catch (CryptographicException) { return null; }   // compte sans magasin (service, conteneur)
        return store.Certificates.Where(c => c.HasPrivateKey && c.NotBefore <= DateTime.Now && c.NotAfter > DateTime.Now && c.Extensions.Any(e => e.Oid?.Value == DevelopmentOid))
            .MaxBy(c => c.NotAfter);
    }

    /// <summary>Certificat du dossier, recréé s'il manque, est illisible ou expire bientôt.</summary>
    public static X509Certificate2 LoadOrCreate(string folder)
    {
        var file = Path.Combine(folder, "localhost.pfx");
        if (File.Exists(file))
        {
            try
            {
                var saved = X509CertificateLoader.LoadPkcs12FromFile(file, null);
                if (saved.NotAfter - DateTime.Now > RenewBefore) return saved;
                saved.Dispose();
            }
            catch (CryptographicException) { }   // fichier abîmé : recréé
        }
        var pfx = Create();
        Directory.CreateDirectory(folder);
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;   // contient la clé privée
        using (var stream = new FileStream(file, options)) stream.Write(pfx);
        return X509CertificateLoader.LoadPkcs12(pfx, null);
    }

    private static byte[] Create()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost, O=SchemAthena", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        foreach (var name in new[] { "localhost", Environment.MachineName }.Distinct(StringComparer.OrdinalIgnoreCase)) names.AddDnsName(name);
        names.AddIpAddress(IPAddress.Loopback);
        names.AddIpAddress(IPAddress.IPv6Loopback);
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(ServerAuthentication)], false));
        var now = DateTimeOffset.Now;
        using var certificate = request.CreateSelfSigned(now.AddDays(-1), now + Validity);
        return certificate.Export(X509ContentType.Pfx);
    }
}
