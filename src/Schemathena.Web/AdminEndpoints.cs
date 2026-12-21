using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Schemathena.Core;

namespace Schemathena;

/// <summary>Administration : versions du modèle, import / export, tables ignorées, conventions.</summary>
internal static class AdminEndpoints
{
    public record VersionRequest(string? Version, string? Comment, bool Force);
    private const long MaxImport = 500_000_000;

    public static void MapAdmin(this IEndpointRouteBuilder app)
    {
        app.MapProtected("").MapGet("/admin", (HttpContext ctx) => Protected.Page(ctx, "admin", "admin"));
        var store = app.ServiceProvider.GetRequiredService<ModelStore>();
        var options = app.ServiceProvider.GetRequiredService<IOptions<SchemathenaOptions>>().Value;
        var api = app.MapProtected("/admin/api");

        api.MapGet("/info", () => new
        {
            database = options.Store != null ? options.Store.GetType().Name : options.Provider,
            tables = store.Tables.Count, diagrams = store.Diagrams.Count, versions = store.Log.All().Count,
            schemas = store.Schemas.Union(store.Documents.All(Collections.Ignore).Select(d => d.Key), StringComparer.OrdinalIgnoreCase).Order(),
        });

        // simulation puis création d'une version du modèle
        IResult Version(VersionRequest r, bool commit)
        {
            try
            {
                var p = Versioning.Preview(store, r.Version, r.Comment);
                if (commit)
                {
                    if (Versioning.IsEmpty(p) && !r.Force) return Results.Text(Texts.Tr("err.noChange"), statusCode: 409);
                    Versioning.Commit(store, p);
                }
                return Results.Json(new { p.Version, p.Summary, empty = Versioning.IsEmpty(p), items = p.Entry.Items.Take(500).Select(i => new { i.Kind, i.Id, i.Op, i.Columns, Lines = i.Lines.Select(Texts.Expand) }) }, ModelStore.Json);
            }
            catch (ArgumentException e) { return Results.Text(e.Message, statusCode: 400); }
        }
        api.MapGet("/versions", () =>
        {
            var all = store.Log.All();
            return Results.Json(all.Select(v => new { v.Version, v.Date, v.Comment, v.Tables, v.Diagrams, v.Initial, changes = v.Items.Count, deletable = ChangeLog.CanDelete(all, v.Version) }), ModelStore.Json);
        });
        api.MapPost("/versions/preview", (VersionRequest r) => Version(r, false));
        api.MapPost("/versions", (VersionRequest r) => Version(r, true));
        // supprime la version, pas les changements : ils sont rattachés à la version voisine (voir ChangeLog.Delete)
        api.MapDelete("/versions/{version}", (string version) =>
        {
            try { return Results.Json(new { heir = store.Log.Delete(version) }); }
            catch (KeyNotFoundException e) { return Results.Text(e.Message, statusCode: 404); }
            catch (InvalidOperationException e) { return Results.Text(e.Message, statusCode: 409); }
        });
        // forme des numéros : formes proposées, et numéro que donnerait une forme (aperçu dans l'administration)
        api.MapGet("/versions/format", (string? format) =>
        {
            format = string.IsNullOrWhiteSpace(format) ? VersionFormat.Current.Format : format.Trim();
            try { VersionFormat.Check(format); }
            catch (System.Text.Json.JsonException e) { return Results.Text(e.Message, statusCode: 400); }
            return Results.Json(new { current = VersionFormat.Current.Format, presets = VersionFormat.Presets, next = store.Log.NextVersion(format, DateTime.Now) });
        });

        api.MapGet("/export", () => Results.File(Exchange.Zip(store.Documents), "application/zip", $"schemathena-{DateTime.Now:yyyyMMdd-HHmm}.zip"));
        api.MapPost("/import", async (HttpContext ctx, bool? replace) =>
        {
            if (ctx.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit) limit.MaxRequestBodySize = MaxImport;
            using var buffer = new MemoryStream();
            await ctx.Request.Body.CopyToAsync(buffer);
            buffer.Position = 0;
            MemoryDocumentStore source;
            try { source = Exchange.Unzip(buffer); }
            catch (InvalidDataException) { return Results.Text(Texts.Tr("err.notZip"), statusCode: 400); }
            if (Collections.All.All(c => !source.All(c).Any()))
                return Results.Text(Texts.Tr("err.nothingToImport"), statusCode: 400);
            int count;
            try { count = store.Import(source, replace == true); }
            catch (System.Text.Json.JsonException e) { return Results.Text(Texts.Tr("err.unreadable", e.Message), statusCode: 400); }
            return Results.Json(new { documents = count, tables = store.Tables.Count, diagrams = store.Diagrams.Count });
        });
        api.MapSync();
        api.MapPost("/reload", () => { store.Load(); return Results.Ok(); });

        // réglages du modèle : noms de schéma et conventions de nommage (JSON ; vide = valeurs par défaut)
        api.MapGet("/settings/{name}", (string name) => Collections.SettingNames.Contains(name)
            ? Results.Text(store.Documents.Get(Collections.Settings, name) ?? "") : Results.NotFound());
        api.MapPut("/settings/{name}", async (string name, HttpContext ctx) =>
        {
            if (!Collections.SettingNames.Contains(name)) return Results.NotFound();
            var text = await new StreamReader(ctx.Request.Body).ReadToEndAsync();
            if (string.IsNullOrWhiteSpace(text)) store.Documents.Delete(Collections.Settings, name);
            else
            {
                try
                {
                    if (name == SchemaNames.Setting) SchemaNames.Parse(text);
                    else if (name == VersionFormat.Setting) VersionFormat.Parse(text);
                    else Conventions.Parse(text);
                }
                catch (System.Text.Json.JsonException e) { return Results.Text(Texts.Tr("err.invalidSetting", e.Message), statusCode: 400); }
                store.Documents.Put(Collections.Settings, name, text);
            }
            store.Load();
            return Results.Ok();
        });

        api.MapGet("/ignore/{schema}", (string schema) => Results.Text(store.Documents.Get(Collections.Ignore, schema) ?? ""));
        api.MapPut("/ignore/{schema}", async (string schema, HttpContext ctx) =>
        {
            var text = await new StreamReader(ctx.Request.Body).ReadToEndAsync();
            var key = DocumentPaths.Safe(schema.Trim().ToUpperInvariant());
            if (string.IsNullOrWhiteSpace(text)) store.Documents.Delete(Collections.Ignore, key);
            else store.Documents.Put(Collections.Ignore, key, text);
            return Results.Ok();
        });
    }
}
