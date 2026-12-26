using Hangfire;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Schemathena.Components;
using Schemathena.Components.Dialogs;
using Schemathena.Core;

namespace Schemathena;

public static class SchemathenaSetup
{
    /// <summary>Le canevas envoie un diagramme entier pour le dupliquer (32 Ko par défaut dans SignalR).</summary>
    private const long MaxMessage = 2_000_000;

    public static WebApplicationBuilder AddSchemathena(this WebApplicationBuilder builder, Action<SchemathenaOptions>? configure = null)
    {
        SchemathenaOptions.RejectOldSection(builder.Configuration);
        var services = builder.Services;
        var options = services.AddOptions<SchemathenaOptions>().Bind(builder.Configuration.GetSection(SchemathenaOptions.Section));
        if (configure != null) options.Configure(configure);
        options.PostConfigure(o => Texts.DefaultLanguage = Texts.Normalize(o.Language) ?? "fr");
        services.AddRazorComponents().AddInteractiveServerComponents()
            .AddHubOptions(o => o.MaximumReceiveMessageSize = MaxMessage);
        services.AddSingleton(sp =>
            new ModelStore(sp.GetRequiredService<IOptions<SchemathenaOptions>>().Value.OpenStore(sp.GetRequiredService<IHostEnvironment>().ContentRootPath)));
        services.AddSingleton<SchemathenaAccess>();
        AddScheduling(builder, configure);
        services.AddScoped<UrlQuery>();
        services.AddScoped<PasswordGuard>();
        services.AddScoped<Components.BrowseState>();
        services.AddScoped<DialogService>();
        services.AddScoped<IDialogs>(sp => sp.GetRequiredService<DialogService>());
        services.AddScoped<TableDialogs>();
        services.AddScoped<DiagramDialogs>();
        services.AddScoped<Components.Editor.EditorHost>();
        services.AddScoped<Components.Admin.Toasts>();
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
        services.AddSingleton<SyncRunner>();
        services.AddSingleton<SyncSourceEditor>();
        services.AddSingleton<SyncScheduler>();
        services.AddSingleton<ISyncScheduler>(sp => sp.GetRequiredService<SyncScheduler>());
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
        var https = app.Services.GetRequiredService<IOptions<SchemathenaOptions>>().Value.RequireHttps;
        if (path == "")
        {
            if (https) app.UseMiddleware<HttpsRequirement>(true);
            app.Use(Localization.Middleware);
            app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
            app.UseAntiforgery();
            Endpoints(app);
            return app;
        }
        app.Map(path, branch =>
        {
            // sans HSTS : il s'appliquerait à tout le domaine de l'hôte
            if (https) branch.UseMiddleware<HttpsRequirement>(false);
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
        e.MapRazorComponents<App>().AddInteractiveServerRenderMode();
    }
}
