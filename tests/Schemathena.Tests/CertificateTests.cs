using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Schemathena.App;

namespace Schemathena.Tests;

public sealed class CertificateTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "schemathena-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }

    [Fact]
    public void A_certificate_is_created_once_for_localhost()
    {
        using var created = LocalCertificate.LoadOrCreate(_folder);
        Assert.True(created.HasPrivateKey);
        Assert.True(created.MatchesHostname("localhost"));
        Assert.True(created.MatchesHostname("127.0.0.1"));
        using var again = LocalCertificate.LoadOrCreate(_folder);
        Assert.Equal(created.Thumbprint, again.Thumbprint);
    }

    [Fact]
    public async Task The_created_certificate_serves_https()
    {
        using var certificate = LocalCertificate.LoadOrCreate(_folder);
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseKestrelHttpsConfiguration().ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0, l => l.UseHttps(certificate)));
        await using var app = builder.Build();
        app.MapGet("/", () => "ok");
        await app.StartAsync();
        string? seen = null;
        using var client = new HttpClient(new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, c, _, _) => { seen = c?.Thumbprint; return true; } });
        Assert.Equal("ok", await client.GetStringAsync(app.Urls.Single()));
        Assert.Equal(certificate.Thumbprint, seen);
    }

    [Fact]
    public void A_damaged_file_is_replaced()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "localhost.pfx"), "x");
        using var created = LocalCertificate.LoadOrCreate(_folder);
        Assert.True(created.HasPrivateKey);
    }

    [Fact]
    public void The_configured_certificate_wins()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Kestrel:Certificates:Default:Path"] = "site.pfx" }).Build();
        Assert.Null(LocalCertificate.Find(configuration, _folder));
        Assert.False(Directory.Exists(_folder));
    }
}
