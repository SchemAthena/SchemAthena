using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Schemathena.Tests;

public class AccessTests
{
    private static bool CanEdit(SchemathenaOptions options, string ip = "127.0.0.1", string host = "localhost:5080", string? header = null)
    {
        var ctx = new DefaultHttpContext();
        ctx.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        ctx.Request.Host = new HostString(host);
        if (header != null) ctx.Request.Headers[header] = "x";
        return new SchemathenaAccess(Options.Create(options)).CanEdit(ctx);
    }

    [Theory]
    [InlineData("127.0.0.1", "localhost:5080", null, true)]
    [InlineData("::1", "[::1]:5080", null, true)]
    [InlineData("192.0.2.10", "localhost:5080", null, false)]
    [InlineData("127.0.0.1", "example.org", null, false)]
    [InlineData("127.0.0.1", "localhost:5080", "X-Forwarded-For", false)]
    [InlineData("127.0.0.1", "localhost:5080", "X-Real-IP", false)]
    [InlineData("127.0.0.1", "localhost:5080", "X-Original-For", false)]
    [InlineData("127.0.0.1", "localhost:5080", "X-Original-Proto", false)]
    [InlineData("127.0.0.1", "localhost:5080", "Forwarded", false)]
    public void Local_mode_only_trusts_direct_local_requests(string ip, string host, string? header, bool expected) =>
        Assert.Equal(expected, CanEdit(new SchemathenaOptions(), ip, host, header));

    [Fact]
    public void None_refuses_and_Everyone_accepts()
    {
        Assert.False(CanEdit(new SchemathenaOptions { Editing = EditingMode.None }));
        Assert.True(CanEdit(new SchemathenaOptions { Editing = EditingMode.Everyone }, ip: "192.0.2.10"));
    }

    [Theory]
    [InlineData(EditingMode.Local, "127.0.0.1", true)]
    [InlineData(EditingMode.Local, "192.0.2.10", false)]
    [InlineData(EditingMode.Everyone, "192.0.2.10", true)]
    [InlineData(EditingMode.None, "127.0.0.1", false)]
    public void Sync_has_its_own_restriction(EditingMode sync, string ip, bool expected)
    {
        Assert.Equal(expected, CanSync(new SchemathenaOptions { Editing = EditingMode.Everyone, Sync = sync }, ip));
        Assert.False(CanSync(new SchemathenaOptions { Editing = EditingMode.None, Sync = sync }, ip));
    }

    private static bool CanSync(SchemathenaOptions options, string ip)
    {
        var ctx = new DefaultHttpContext();
        ctx.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        ctx.Request.Host = new HostString("localhost:5080");
        return new SchemathenaAccess(Options.Create(options)).CanSync(ctx);
    }

    [Fact]
    public void Host_rule_wins_over_editing_mode() =>
        Assert.False(CanEdit(new SchemathenaOptions { Editing = EditingMode.Everyone, CanEdit = _ => false }));
}
