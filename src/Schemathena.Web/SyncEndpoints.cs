using System.Data.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Schemathena.Core;

namespace Schemathena;

/// <summary>Synchro depuis l'administration, avec les connecteurs enregistrés par l'hôte.</summary>
internal static class SyncEndpoints
{
    /// <summary>Apply absent = simulation.</summary>
    public record SyncRequest(string? Connector, string? Address, string? User, string? Password, string? Schemas, bool Apply, bool Prune);

    public static void MapSync(this IEndpointRouteBuilder api)
    {
        // vide = synchro indisponible : la page n'affiche pas l'onglet
        api.MapGet("/connectors", (HttpContext ctx, SchemathenaAccess access, IEnumerable<ICatalogConnector> connectors) =>
            access.CanSync(ctx) ? connectors.Select(c => new { c.Id, c.Name, c.AddressExample }) : []);

        api.MapPost("/sync", (SyncRequest r, HttpContext ctx, SchemathenaAccess access, IEnumerable<ICatalogConnector> connectors, ModelStore store) =>
        {
            if (!access.CanSync(ctx)) return Results.Text(Texts.Tr("err.syncForbidden"), statusCode: 403);
            if (connectors.FirstOrDefault(c => c.Id == r.Connector) is not { } connector)
                return Results.Text(Texts.Tr("err.unknownConnector", r.Connector ?? "", string.Join(", ", connectors.Select(c => c.Id))), statusCode: 400);
            var schemas = CatalogSync.ParseSchemas(r.Schemas);
            if (string.IsNullOrWhiteSpace(r.Address) || schemas.Length == 0)
                return Results.Text(Texts.Tr("err.syncFields"), statusCode: 400);
            try
            {
                using var session = connector.Open(new CatalogLogin(r.Address.Trim(), r.User?.Trim() ?? "", r.Password ?? ""));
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
    }
}
