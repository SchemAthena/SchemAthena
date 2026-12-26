using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Schemathena.Tests;

public class HttpsTests
{
    [Theory]
    [InlineData("https://db.example.org/admin", true)]
    [InlineData("http://localhost:5080/admin", true)]
    [InlineData("http://127.0.0.1:5080/admin", true)]
    [InlineData("http://192.0.2.10:5080/admin", false)]
    [InlineData("http://db.example.org/admin", false)]
    public void A_password_is_refused_only_when_it_would_travel_in_clear(string uri, bool allowed)
    {
        var guard = new PasswordGuard(new FakeNavigation(uri));
        Assert.Equal(allowed, guard.Allowed);
        guard.Check(null);
        guard.Check("");   // mot de passe enregistré : rien ne circule
        if (allowed) guard.Check("pw"); else Assert.Throws<ArgumentException>(() => guard.Check("pw"));
    }

    [Theory]
    [InlineData(null, "http://localhost:5080;https://+:5443", 5443)]
    [InlineData("8443", "https://localhost:5443", 8443)]
    [InlineData(null, "http://localhost:5080", null)]
    public void The_https_port_comes_from_the_configuration_or_the_addresses(string? configured, string urls, int? expected) =>
        Assert.Equal(expected, HttpsRequirement.Port(configured, urls.Split(';')));

    private static async Task<(bool Served, HttpContext Context)> Send(string scheme, string host, string? proto = null, bool hsts = true)
    {
        var served = false;
        await using var app = WebApplication.CreateBuilder().Build();
        var middleware = new HttpsRequirement(_ => { served = true; return Task.CompletedTask; }, hsts,
            app.Services.GetRequiredService<IServer>(), app.Configuration, NullLogger<HttpsRequirement>.Instance);
        var ctx = new DefaultHttpContext();
        (ctx.Request.Scheme, ctx.Request.Host, ctx.Request.PathBase, ctx.Request.Path) = (scheme, new HostString(host), "/base", "/tables");
        ctx.Request.QueryString = new("?q=a");
        if (proto != null) ctx.Request.Headers["X-Forwarded-Proto"] = proto;
        await middleware.Invoke(ctx);
        return (served, ctx);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("http")]
    [InlineData("http, https")]
    public async Task Http_is_redirected_and_never_served(string? proto)
    {
        var (served, ctx) = await Send("http", "db.example.org:5080", proto);
        Assert.False(served);
        Assert.Equal((307, "https://db.example.org/base/tables?q=a"), (ctx.Response.StatusCode, ctx.Response.Headers.Location.ToString()));
        Assert.Equal(0, ctx.Response.Headers.StrictTransportSecurity.Count);
    }

    [Fact]
    public async Task A_proxy_that_handles_https_is_not_redirected_and_stays_visible()
    {
        var (served, ctx) = await Send("http", "db.example.org", "https");
        Assert.True(served);
        Assert.Equal("https", ctx.Request.Scheme);
        Assert.True(ctx.Request.Headers.ContainsKey("X-Forwarded-Proto"));   // SchemathenaAccess s'en sert pour refuser « Local »
    }

    [Theory]
    [InlineData("db.example.org", true, true)]
    [InlineData("db.example.org", false, false)]
    [InlineData("localhost:5443", true, false)]
    public async Task Hsts_is_sent_at_the_root_but_not_on_localhost(string host, bool hsts, bool expected)
    {
        var (served, ctx) = await Send("https", host, hsts: hsts);
        Assert.True(served);
        Assert.Equal(expected, ctx.Response.Headers.StrictTransportSecurity.Count > 0);
    }
}
