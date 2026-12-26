using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Schemathena;

/// <summary>Droit de modification pour une requête.</summary>
public class SchemathenaAccess(IOptions<SchemathenaOptions> options)
{
    public bool CanEdit(HttpContext? ctx)
    {
        if (ctx == null) return false;
        var o = options.Value;
        if (o.CanEdit != null) return o.CanEdit(ctx);
        return Allows(o.Editing, ctx);
    }

    /// <summary>Synchro depuis le site : droit de modifier, et réglage Sync.</summary>
    public bool CanSync(HttpContext ctx) => CanEdit(ctx) && Allows(options.Value.Sync, ctx);

    private static bool Allows(EditingMode mode, HttpContext ctx) =>
        mode switch { EditingMode.Everyone => true, EditingMode.None => false, _ => IsLocal(ctx) };

    // en-têtes ajoutés par les relais : leur présence suffit à ne plus se croire « local »
    // (X-Original-* : ceux que UseForwardedHeaders laisse à la place des X-Forwarded-* qu'il a pris en compte)
    private static readonly string[] ProxyHeaders =
        { "X-Forwarded-For", "X-Forwarded-Host", "X-Forwarded-Proto", "X-Original-For", "X-Original-Host", "X-Original-Proto", "X-Real-IP", "Forwarded", "Via" };

    // « local » : connexion depuis cette machine, sans relais, et adressée à localhost (pas de détournement DNS).
    // Un relais local qui n'ajoute aucun de ces en-têtes est indétectable : la documentation demande alors Editing=None ou CanEdit.
    private static bool IsLocal(HttpContext ctx) =>
        ctx.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip)
        && !ProxyHeaders.Any(ctx.Request.Headers.ContainsKey)
        && ctx.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]";
}
