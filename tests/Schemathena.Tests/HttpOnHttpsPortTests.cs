using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Schemathena.App;

namespace Schemathena.Tests;

public sealed class HttpOnHttpsPortTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "schemathena-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }

    [Theory]
    [InlineData("GET /tables?q=a%20b HTTP/1.1\r\nHost: localhost:8020", "https://localhost:8020/tables?q=a%20b")]
    [InlineData("GET / HTTP/1.1\r\nAccept: */*\r\nhost: 127.0.0.1:8020", "https://127.0.0.1:8020/")]
    [InlineData("GET //evil.example/ HTTP/1.1\r\nHost: localhost:8020", "https://localhost:8020//evil.example/")]
    [InlineData("GET / HTTP/1.1\r\nHost: a@evil.example", null)]
    [InlineData("GET http://evil.example/ HTTP/1.1\r\nHost: localhost", null)]
    [InlineData("GET / HTTP/1.1", null)]
    [InlineData("n'importe quoi", null)]
    public void The_address_keeps_its_host_port_and_path(string headers, string? expected) =>
        Assert.Equal(expected, HttpOnHttpsPort.Location(headers));

    private async Task<WebApplication> Start()
    {
        var certificate = LocalCertificate.LoadOrCreate(_folder);
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseKestrelHttpsConfiguration().UseUrls("https://127.0.0.1:0", "http://127.0.0.1:0").ConfigureKestrel(k =>
        {
            k.ConfigureHttpsDefaults(h => h.ServerCertificate = certificate);
            k.ConfigureEndpointDefaults(HttpOnHttpsPort.Redirect);
        });
        var app = builder.Build();
        app.MapGet("/tables", () => "ok");
        await app.StartAsync();
        return app;
    }

    private static HttpClient Client() => new(new HttpClientHandler { AllowAutoRedirect = false, ServerCertificateCustomValidationCallback = (_, _, _, _) => true });

    [Fact]
    public async Task Http_on_the_https_port_is_redirected_and_the_rest_is_untouched()
    {
        await using var app = await Start();
        var https = app.Urls.Single(u => u.StartsWith("https:"));
        using var client = Client();
        Assert.Equal("ok", await client.GetStringAsync(https + "/tables"));
        Assert.Equal("ok", await client.GetStringAsync(app.Urls.Single(u => u.StartsWith("http:")) + "/tables"));   // adresse HTTP voulue (relais)
        using var answer = await client.GetAsync(https.Replace("https:", "http:") + "/tables?q=a");
        Assert.Equal((HttpStatusCode.TemporaryRedirect, https + "/tables?q=a"), (answer.StatusCode, answer.Headers.Location?.ToString()));
    }

    [Fact]
    public async Task A_request_sent_in_pieces_is_understood()
    {
        await using var app = await Start();
        using var tcp = new TcpClient();
        await tcp.ConnectAsync(IPAddress.Loopback, new Uri(app.Urls.Single(u => u.StartsWith("https:"))).Port);
        var stream = tcp.GetStream();
        foreach (var part in new[] { "G", "ET /a HTTP/1.1\r\nHo", "st: x:1\r\n\r\n" })
        {
            await stream.WriteAsync(Encoding.ASCII.GetBytes(part));
            await Task.Delay(50);
        }
        Assert.Contains("Location: https://x:1/a\r\n", await new StreamReader(stream).ReadToEndAsync());
    }
}
