using System.Data.Common;
using Hangfire;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Schemathena.Core;

namespace Schemathena;

/// <summary>Synchro depuis l'administration, avec les connecteurs enregistrés par l'hôte, et sources enregistrées (planifiées par Hangfire).</summary>
internal static class SyncEndpoints
{
    /// <summary>
    /// Apply absent = simulation. Source : base enregistrée, dont le mot de passe est utilisé ; type, adresse et utilisateur
    /// sont alors ceux de la source (jamais ceux de la requête : le mot de passe ne peut pas partir vers une autre base).
    /// </summary>
    public record SyncRequest(string? Connector, string? Address, string? User, string? Password, string? Schemas, bool Apply, bool Prune, string? Source = null);

    /// <summary>Password : null ou vide = inchangé ; ClearPassword = l'oublier.</summary>
    public record SourceRequest(string? Name, string? Connector, string? Address, string? User, string? Password, bool ClearPassword, string? Schemas, bool Prune, string? Cron, bool Enabled);

    public record TestRequest(string? Connector, string? Address, string? User, string? Password, string? Source);

    public static void MapSync(this IEndpointRouteBuilder api)
    {
        // vide = synchro indisponible : la page n'affiche pas l'onglet
        api.MapGet("/connectors", (HttpContext ctx, SchemathenaAccess access, IEnumerable<ICatalogConnector> connectors) =>
            access.CanSync(ctx) ? connectors.Select(c => new { c.Id, c.Name, c.AddressExample }) : []);

        // « Tester la connexion » du formulaire d'une base : ouvre puis referme une connexion, sans rien lire.
        // Mot de passe vide + Source : celui enregistré, seulement si type, adresse et compte n'ont pas changé.
        api.MapPost("/sync/test", (TestRequest r, HttpContext ctx, SchemathenaAccess access, IEnumerable<ICatalogConnector> connectors, SyncSources sources) =>
        {
            if (!access.CanSync(ctx)) return Results.Text(Texts.Tr("err.syncForbidden"), statusCode: 403);
            if (connectors.FirstOrDefault(c => c.Id == r.Connector) is not { } connector)
                return Results.Text(Texts.Tr("err.unknownConnector", r.Connector ?? "", string.Join(", ", connectors.Select(c => c.Id))), statusCode: 400);
            if (string.IsNullOrWhiteSpace(r.Address)) return Results.Text(Texts.Tr("err.testAddress"), statusCode: 400);
            string address = r.Address.Trim(), user = r.User?.Trim() ?? "", password = r.Password ?? "";
            if (password == "" && !string.IsNullOrEmpty(r.Source) && sources.Get(r.Source) is { } s)
            {
                if (s.Connector != connector.Id || s.Address != address || s.User != user)
                    return Results.Text(Texts.Tr("err.testPassword"), statusCode: 400);
                try { password = sources.Password(s); }
                catch (InvalidOperationException e) { return Results.Text(e.Message, statusCode: 400); }
            }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                using var session = connector.Open(new CatalogLogin(address, user, password));
                return Results.Json(new { server = session.ServerVersion, ms = watch.ElapsedMilliseconds });
            }
            catch (Exception e) when (e is DbException or InvalidOperationException or ArgumentException or IOException or TimeoutException)
            {
                return Results.Text(Texts.Tr("err.syncFailed", connector.Name, e.Message), statusCode: 400);
            }
        });

        api.MapPost("/sync", (SyncRequest r, HttpContext ctx, SchemathenaAccess access, IEnumerable<ICatalogConnector> connectors, ModelStore store, SyncSources sources) =>
        {
            if (!access.CanSync(ctx)) return Results.Text(Texts.Tr("err.syncForbidden"), statusCode: 403);
            string? connectorId = r.Connector, address = r.Address, user = r.User, password = r.Password;
            if (!string.IsNullOrEmpty(r.Source))
            {
                if (sources.Get(r.Source) is not { } s) return Results.Text(Texts.Tr("err.sourceUnknown"), statusCode: 404);
                connectorId = s.Connector; address = s.Address; user = s.User;
                if (string.IsNullOrEmpty(password))
                    try { password = sources.Password(s); }
                    catch (InvalidOperationException e) { return Results.Text(e.Message, statusCode: 400); }
            }
            if (connectors.FirstOrDefault(c => c.Id == connectorId) is not { } connector)
                return Results.Text(Texts.Tr("err.unknownConnector", connectorId ?? "", string.Join(", ", connectors.Select(c => c.Id))), statusCode: 400);
            var schemas = CatalogSync.ParseSchemas(r.Schemas);
            if (string.IsNullOrWhiteSpace(address) || schemas.Length == 0)
                return Results.Text(Texts.Tr("err.syncFields"), statusCode: 400);
            try
            {
                using var session = connector.Open(new CatalogLogin(address.Trim(), user?.Trim() ?? "", password ?? ""));
                var reports = CatalogSync.Run(store, session, schemas, dry: !r.Apply, r.Prune);
                return Results.Json(reports.Select(s => new
                {
                    s.Source, s.Owner, s.Unreadable, s.InDb, s.InModel, s.Added, s.Removed, s.Excluded, s.Ignored, s.IgnoredRemoved, s.OtherUpdates,
                    changed = s.Changed.OrderBy(c => c.Key).Select(c => new { table = c.Key, lines = c.Value }),
                }), ModelStore.Json);
            }
            catch (Exception e) when (e is DbException or InvalidOperationException or ArgumentException or IOException or TimeoutException)
            {
                return Results.Text(Texts.Tr("err.syncFailed", connector.Name, e.Message), statusCode: 400);
            }
        });

        // ---- sources enregistrées : le mot de passe n'est jamais renvoyé, seulement sa présence
        var group = api.MapGroup("/sync/sources").AddEndpointFilter(async (c, next) =>
            c.HttpContext.RequestServices.GetService(typeof(SchemathenaAccess)) is SchemathenaAccess a && a.CanSync(c.HttpContext)
                ? await next(c) : Results.Text(Texts.Tr("err.syncForbidden"), statusCode: 403));

        static object View(SyncSource s) => new
        {
            s.Id, s.Name, s.Connector, s.Address, s.User, s.Schemas, s.Prune, s.Cron, s.Enabled, s.LastRun, s.LastOk, s.LastMessage,
            hasPassword = s.Secret != null,
        };

        group.MapGet("", (SyncSources sources) => Results.Json(sources.All().Select(View), ModelStore.Json));

        IResult Save(string? id, SourceRequest r, SyncSources sources, SyncScheduler scheduler, IEnumerable<ICatalogConnector> connectors)
        {
            var s = id == null ? new SyncSource { Id = Guid.NewGuid().ToString("N")[..12] } : sources.Get(id);
            if (s == null) return Results.Text(Texts.Tr("err.sourceUnknown"), statusCode: 404);
            if (string.IsNullOrWhiteSpace(r.Name) || string.IsNullOrWhiteSpace(r.Address) || CatalogSync.ParseSchemas(r.Schemas).Length == 0)
                return Results.Text(Texts.Tr("err.sourceFields"), statusCode: 400);
            if (connectors.All(c => c.Id != r.Connector))
                return Results.Text(Texts.Tr("err.unknownConnector", r.Connector ?? "", string.Join(", ", connectors.Select(c => c.Id))), statusCode: 400);
            var cron = string.IsNullOrWhiteSpace(r.Cron) ? null : r.Cron.Trim();
            if (cron != null && !SyncScheduler.IsValidCron(cron)) return Results.Text(Texts.Tr("err.cron", cron), statusCode: 400);
            // une autre base ou un autre compte : l'ancien mot de passe ne doit pas la suivre
            var moved = id != null && (s.Connector != r.Connector || s.Address != r.Address.Trim() || s.User != (r.User?.Trim() ?? ""));
            s.Name = r.Name.Trim(); s.Connector = r.Connector!; s.Address = r.Address.Trim(); s.User = r.User?.Trim() ?? "";
            s.Schemas = string.Join(", ", CatalogSync.ParseSchemas(r.Schemas)); s.Prune = r.Prune; s.Cron = cron; s.Enabled = r.Enabled;
            if (!string.IsNullOrEmpty(r.Password)) sources.SetPassword(s, r.Password);
            else if (r.ClearPassword || moved) s.Secret = null;
            try { scheduler.Apply(s); }
            catch (ArgumentException e) { return Results.Text(Texts.Tr("err.cron", e.Message), statusCode: 400); }
            sources.Save(s);
            return Results.Json(View(s), ModelStore.Json);
        }
        group.MapPost("", (SourceRequest r, SyncSources sources, SyncScheduler scheduler, IEnumerable<ICatalogConnector> connectors) => Save(null, r, sources, scheduler, connectors));
        group.MapPut("/{id}", (string id, SourceRequest r, SyncSources sources, SyncScheduler scheduler, IEnumerable<ICatalogConnector> connectors) => Save(id, r, sources, scheduler, connectors));
        group.MapDelete("/{id}", (string id, SyncSources sources, SyncScheduler scheduler) =>
        {
            scheduler.Remove(id);
            sources.Delete(id);
            return Results.Ok();
        });
        // exécution immédiate en tâche de fond (Hangfire) : le résultat s'affiche dans la liste
        group.MapPost("/{id}/run", (string id, SyncSources sources, IBackgroundJobClient jobs) =>
        {
            if (sources.Get(id) == null) return Results.Text(Texts.Tr("err.sourceUnknown"), statusCode: 404);
            jobs.Enqueue<SyncJob>(j => j.Run(id));
            return Results.Accepted();
        });
    }
}
