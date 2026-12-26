using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Schemathena;

/// <summary>
/// Réglage RequireHttps (actif par défaut) : toute requête en HTTP est redirigée vers HTTPS, jamais servie. Remplace UseHttpsRedirection, qui laisse passer
/// quand il ignore le port, et UseForwardedHeaders, qui efface l'en-tête dont SchemathenaAccess se sert pour reconnaître un relais.
/// </summary>
public class HttpsRequirement(RequestDelegate next, bool hsts, IServer server, IConfiguration configuration, ILogger<HttpsRequirement> logger)
{
    private const int DefaultPort = 443;
    private const string Hsts = "max-age=2592000";   // 30 jours, comme UseHsts
    private int? _port;

    public Task Invoke(HttpContext ctx)
    {
        // relais qui gère le HTTPS ; un visiteur qui invente cet en-tête ne trompe que lui-même
        if (IsForwardedHttps(ctx.Request.Headers["X-Forwarded-Proto"])) ctx.Request.Scheme = Uri.UriSchemeHttps;
        if (ctx.Request.IsHttps)
        {
            // pas sur localhost : le navigateur l'appliquerait à tous les sites de développement de la machine
            if (hsts && ctx.Request.Host.Host is not ("localhost" or "127.0.0.1" or "[::1]")) ctx.Response.Headers.StrictTransportSecurity = Hsts;
            return next(ctx);
        }
        var port = _port ??= FindPort();
        var host = port == DefaultPort ? new HostString(ctx.Request.Host.Host) : new HostString(ctx.Request.Host.Host, port);
        ctx.Response.StatusCode = StatusCodes.Status307TemporaryRedirect;
        ctx.Response.Headers.Location = UriHelper.BuildAbsolute(Uri.UriSchemeHttps, host, ctx.Request.PathBase, ctx.Request.Path, ctx.Request.QueryString);
        return Task.CompletedTask;
    }

    private int FindPort()
    {
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses ?? [];
        if (Port(configuration["HTTPS_PORT"], addresses) is { } port) return port;
        logger.LogWarning("RequireHttps : aucune adresse HTTPS configurée (Urls), redirection vers le port {Port}", DefaultPort);
        return DefaultPort;
    }

    /// <summary>Port HTTPS : celui de la configuration (ASPNETCORE_HTTPS_PORT), sinon celui de la première adresse HTTPS écoutée.</summary>
    public static int? Port(string? configured, IEnumerable<string> addresses) =>
        int.TryParse(configured, out var port) ? port
        : addresses.Select(BindingAddress.Parse).FirstOrDefault(a => a.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))?.Port;

    /// <summary>Plusieurs relais : la première valeur est celle vue par le navigateur.</summary>
    private static bool IsForwardedHttps(string? header) =>
        header?.Split(',')[0].Trim().Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) == true;
}
