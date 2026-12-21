using System.Net;
using Hangfire;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Schemathena.Components;
using Schemathena.Core;
using Schemathena.Data;

namespace Schemathena;

/// <summary>Qui peut modifier (éditeur et administration), ou lancer une synchro.</summary>
public enum EditingMode
{
    /// <summary>Seulement depuis la machine qui héberge l'application (défaut).</summary>
    Local,
    /// <summary>Tous ceux qui accèdent à l'application : à réserver à un réseau ou un hôte qui filtre lui-même.</summary>
    Everyone,
    /// <summary>Personne : consultation seule.</summary>
    None,
}

/// <summary>Réglages, lus dans la section « Schemathena » de la configuration puis ajustables en code.</summary>
public class SchemathenaOptions
{
    public const string Section = "Schemathena";
    /// <summary>Moteur de base : « sqlite », ou un fournisseur enregistré avec DatabaseProviders.Register.</summary>
    public string Provider { get; set; } = "sqlite";
    /// <summary>Chaîne de connexion ; vide = fichier schemathena.db dans DataDirectory.</summary>
    public string? ConnectionString { get; set; }
    /// <summary>Dossier de la base embarquée, relatif à la racine de l'application.</summary>
    public string DataDirectory { get; set; } = "data";
    public EditingMode Editing { get; set; } = EditingMode.Local;
    /// <summary>Qui, parmi ceux qui peuvent modifier, peut lancer une synchro depuis le site : elle ouvre une connexion du serveur vers l'adresse saisie.</summary>
    public EditingMode Sync { get; set; } = EditingMode.Local;
    /// <summary>Langue de l'interface par défaut : « fr » ou « en ». Chaque visiteur peut en changer depuis l'en-tête (cookie).</summary>
    public string Language { get; set; } = "fr";
    /// <summary>Règle propre à l'hôte, prioritaire sur Editing : ctx => ctx.User.IsInRole("dba").</summary>
    public Func<HttpContext, bool>? CanEdit { get; set; }
    /// <summary>Stockage fourni par l'hôte, à la place d'une base.</summary>
    public IDocumentStore? Store { get; set; }
    /// <summary>
    /// SchemAthena configure lui-même Hangfire (stockage en mémoire, serveur de tâches) pour les synchros planifiées.
    /// false si l'hôte a déjà son Hangfire : les tâches sont alors ajoutées au sien.
    /// </summary>
    public bool ConfigureHangfire { get; set; } = true;
    /// <summary>
    /// Dossier des clés qui chiffrent les mots de passe des sources de synchro, relatif à la racine de l'application ;
    /// vide = « keys » dans DataDirectory. Sans effet si l'hôte a configuré la protection des données (PersistKeysTo…).
    /// </summary>
    public string? KeysDirectory { get; set; }

    public IDocumentStore OpenStore(string root)
    {
        if (Store != null) return Store;
        if (!string.IsNullOrWhiteSpace(ConnectionString)) return DatabaseProviders.Open(Provider, ConnectionString);
        if (!Provider.Equals("sqlite", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(Texts.Tr("err.connectionString", Provider, Section));
        string file = Path.Combine(root, DataDirectory, "schemathena.db"), old = Path.Combine(root, DataDirectory, "structuradb.db");
        return DatabaseProviders.OpenSqliteFile(!File.Exists(file) && File.Exists(old) ? old : file);   // base d'avant le changement de nom
    }

    /// <summary>Refuse les réglages de l'ancienne section « StructuraDB » : ignorés en silence, ils pourraient ouvrir la modification.</summary>
    public static void RejectOldSection(IConfiguration configuration)
    {
        if (configuration.GetSection("StructuraDB").Exists())
            throw new InvalidOperationException(Texts.Tr("err.oldSection", Section));
    }
}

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
    private static readonly string[] ProxyHeaders = { "X-Forwarded-For", "X-Forwarded-Host", "X-Forwarded-Proto", "X-Real-IP", "Forwarded", "Via" };

    // « local » : connexion depuis cette machine, sans relais, et adressée à localhost (pas de détournement DNS).
    // Un relais local qui n'ajoute aucun de ces en-têtes est indétectable : la documentation demande alors Editing=None ou CanEdit.
    private static bool IsLocal(HttpContext ctx) =>
        ctx.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip)
        && !ProxyHeaders.Any(ctx.Request.Headers.ContainsKey)
        && ctx.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]";
}

public static class SchemathenaSetup
{
    public static WebApplicationBuilder AddSchemathena(this WebApplicationBuilder builder, Action<SchemathenaOptions>? configure = null)
    {
        SchemathenaOptions.RejectOldSection(builder.Configuration);
        var services = builder.Services;
        var options = services.AddOptions<SchemathenaOptions>().Bind(builder.Configuration.GetSection(SchemathenaOptions.Section));
        if (configure != null) options.Configure(configure);
        options.PostConfigure(o => Texts.DefaultLanguage = Texts.Normalize(o.Language) ?? "fr");
        services.AddRazorComponents().AddInteractiveServerComponents();
        services.AddSingleton(sp =>
            new ModelStore(sp.GetRequiredService<IOptions<SchemathenaOptions>>().Value.OpenStore(sp.GetRequiredService<IHostEnvironment>().ContentRootPath)));
        services.AddSingleton<SchemathenaAccess>();
        AddScheduling(builder, configure);
        services.AddScoped<UrlQuery>();
        services.AddScoped<Components.BrowseState>();
        return builder;
    }

    /// <summary>Sources de synchro (mots de passe chiffrés) et leur planification par Hangfire.</summary>
    private static void AddScheduling(WebApplicationBuilder builder, Action<SchemathenaOptions>? configure)
    {
        var services = builder.Services;
        // réglages lus dès maintenant : ils décident de ce qui est enregistré
        var o = new SchemathenaOptions();
        builder.Configuration.GetSection(SchemathenaOptions.Section).Bind(o);
        configure?.Invoke(o);

        // clés dans le dossier des données (volume Docker), sauf si l'hôte a choisi où les garder
        services.AddDataProtection().SetApplicationName("Schemathena");
        services.AddOptions<KeyManagementOptions>().PostConfigure<IHostEnvironment, ILoggerFactory>((km, env, logs) =>
        {
            if (km.XmlRepository != null) return;
            var dir = Path.Combine(env.ContentRootPath, string.IsNullOrWhiteSpace(o.KeysDirectory) ? Path.Combine(o.DataDirectory, "keys") : o.KeysDirectory);
            km.XmlRepository = new FileSystemXmlRepository(new DirectoryInfo(dir), logs);
            // sous Windows, les clés elles-mêmes sont chiffrées pour la machine (DPAPI)
            if (km.XmlEncryptor == null && OperatingSystem.IsWindows()) km.XmlEncryptor = new DpapiXmlEncryptor(protectToLocalMachine: true, logs);
        });

        if (o.ConfigureHangfire)
        {
            services.AddHangfire(c => c.SetDataCompatibilityLevel(CompatibilityLevel.Version_180).UseSimpleAssemblyNameTypeSerializer().UseRecommendedSerializerSettings().UseInMemoryStorage());
            services.AddHangfireServer(s => { s.WorkerCount = 1; s.ServerName = "schemathena"; });
        }
        services.AddSingleton<SyncSources>();
        services.AddSingleton<SyncScheduler>();
        services.AddHostedService(sp => sp.GetRequiredService<SyncScheduler>());
        services.AddTransient<SyncJob>();
    }

    /// <summary>
    /// Monte SchemAthena à la racine (path vide) ou sous un chemin, par exemple « /schemathena ».
    /// À appeler après UseAuthentication / UseAuthorization si CanEdit s'appuie sur l'utilisateur.
    /// </summary>
    public static WebApplication MapSchemathena(this WebApplication app, string path = "")
    {
        path = path.TrimEnd('/');
        if (path == "")
        {
            app.Use(Localization.Middleware);
            app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
            app.UseAntiforgery();
            Endpoints(app);
            return app;
        }
        app.Map(path, branch =>
        {
            // l'hôte a pu associer une de ses routes (page « attrape-tout ») : on route à nouveau dans la branche
            branch.Use((ctx, next) => { ctx.SetEndpoint(null); ctx.Request.RouteValues.Clear(); return next(); });
            branch.Use(Localization.Middleware);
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
        e.MapLocalization();
        e.MapExport();
        e.MapEditor();
        e.MapAdmin();
        e.MapManage();
        e.MapRazorComponents<App>().AddInteractiveServerRenderMode();
    }
}
