using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using StructuraDB.Components;
using StructuraDB.Core;
using StructuraDB.Data;

namespace StructuraDB;

/// <summary>Qui peut modifier (éditeur et administration).</summary>
public enum EditingMode
{
    /// <summary>Seulement depuis la machine qui héberge l'application (défaut).</summary>
    Local,
    /// <summary>Tous ceux qui accèdent à l'application : à réserver à un réseau ou un hôte qui filtre lui-même.</summary>
    Everyone,
    /// <summary>Personne : consultation seule.</summary>
    None,
}

/// <summary>Réglages, lus dans la section « StructuraDB » de la configuration puis ajustables en code.</summary>
public class StructuraOptions
{
    public const string Section = "StructuraDB";
    /// <summary>Moteur de base : « sqlite », ou un fournisseur enregistré avec DatabaseProviders.Register.</summary>
    public string Provider { get; set; } = "sqlite";
    /// <summary>Chaîne de connexion ; vide = fichier structuradb.db dans DataDirectory.</summary>
    public string? ConnectionString { get; set; }
    /// <summary>Dossier de la base embarquée, relatif à la racine de l'application.</summary>
    public string DataDirectory { get; set; } = "data";
    public EditingMode Editing { get; set; } = EditingMode.Local;
    /// <summary>Règle propre à l'hôte, prioritaire sur Editing : ctx => ctx.User.IsInRole("dba").</summary>
    public Func<HttpContext, bool>? CanEdit { get; set; }
    /// <summary>Stockage fourni par l'hôte, à la place d'une base.</summary>
    public IDocumentStore? Store { get; set; }

    public IDocumentStore OpenStore(string root)
    {
        if (Store != null) return Store;
        if (!string.IsNullOrWhiteSpace(ConnectionString)) return DatabaseProviders.Open(Provider, ConnectionString);
        if (!Provider.Equals("sqlite", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"La base « {Provider} » demande une chaîne de connexion ({Section}:ConnectionString).");
        return DatabaseProviders.OpenSqliteFile(Path.Combine(root, DataDirectory, "structuradb.db"));
    }
}

/// <summary>Droit de modification pour une requête.</summary>
public class StructuraAccess(IOptions<StructuraOptions> options)
{
    public bool CanEdit(HttpContext? ctx)
    {
        if (ctx == null) return false;
        var o = options.Value;
        if (o.CanEdit != null) return o.CanEdit(ctx);
        return o.Editing switch { EditingMode.Everyone => true, EditingMode.None => false, _ => IsLocal(ctx) };
    }

    // en-têtes ajoutés par les relais : leur présence suffit à ne plus se croire « local »
    private static readonly string[] ProxyHeaders = { "X-Forwarded-For", "X-Forwarded-Host", "X-Forwarded-Proto", "X-Real-IP", "Forwarded", "Via" };

    // « local » : connexion depuis cette machine, sans relais, et adressée à localhost (pas de détournement DNS).
    // Un relais local qui n'ajoute aucun de ces en-têtes est indétectable : la documentation demande alors Editing=None ou CanEdit.
    private static bool IsLocal(HttpContext ctx) =>
        ctx.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip)
        && !ProxyHeaders.Any(ctx.Request.Headers.ContainsKey)
        && ctx.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]";
}

public static class StructuraSetup
{
    public static WebApplicationBuilder AddStructuraDB(this WebApplicationBuilder builder, Action<StructuraOptions>? configure = null)
    {
        var services = builder.Services;
        var options = services.AddOptions<StructuraOptions>().Bind(builder.Configuration.GetSection(StructuraOptions.Section));
        if (configure != null) options.Configure(configure);
        services.AddRazorComponents().AddInteractiveServerComponents();
        services.AddSingleton(sp =>
            new ModelStore(sp.GetRequiredService<IOptions<StructuraOptions>>().Value.OpenStore(sp.GetRequiredService<IHostEnvironment>().ContentRootPath)));
        services.AddSingleton<StructuraAccess>();
        services.AddScoped<UrlQuery>();
        services.AddScoped<Components.BrowseState>();
        return builder;
    }

    /// <summary>
    /// Monte StructuraDB à la racine (path vide) ou sous un chemin, par exemple « /structura ».
    /// À appeler après UseAuthentication / UseAuthorization si CanEdit s'appuie sur l'utilisateur.
    /// </summary>
    public static WebApplication MapStructuraDB(this WebApplication app, string path = "")
    {
        path = path.TrimEnd('/');
        if (path == "")
        {
            app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
            app.UseAntiforgery();
            Endpoints(app);
            return app;
        }
        app.Map(path, branch =>
        {
            // l'hôte a pu associer une de ses routes (page « attrape-tout ») : on route à nouveau dans la branche
            branch.Use((ctx, next) => { ctx.SetEndpoint(null); ctx.Request.RouteValues.Clear(); return next(); });
            branch.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
            branch.UseRouting();
            branch.UseAntiforgery();
            branch.UseEndpoints(Endpoints);
        });
        return app;
    }

    private static void Endpoints(IEndpointRouteBuilder e)
    {
        e.MapStaticAssets();
        e.MapExport();
        e.MapEditor();
        e.MapAdmin();
        e.MapManage();
        e.MapRazorComponents<App>().AddInteractiveServerRenderMode();
    }
}
