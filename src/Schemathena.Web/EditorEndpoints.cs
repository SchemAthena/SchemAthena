using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Schemathena.Core;

namespace Schemathena;

/// <summary>Éditeur de diagrammes : la page « editeur » et son API.</summary>
internal static class EditorEndpoints
{
    public static void MapEditor(this IEndpointRouteBuilder app)
    {
        app.MapProtected("").MapGet("/editeur", (HttpContext ctx) => Protected.Page(ctx, "editor", "diagrammes"));
        var store = app.ServiceProvider.GetRequiredService<ModelStore>();

        // code : lettres (accents compris), chiffres, espace, . _ -
        var validCode = new Regex(@"^[\p{L}\p{N}][\p{L}\p{N} ._-]{0,79}$");
        IResult Invalid() => Results.BadRequest("Code invalide : lettres, chiffres, espace, point, tiret ou soulignement (80 caractères au plus).");

        var api = app.MapProtected("/editeur/api");
        api.MapGet("/info", () => new { tables = store.Tables.Count });
        api.MapPost("/reload", () => { store.Load(); return Results.Ok(); });

        api.MapGet("/diagrams", () => store.Diagrams.OrderBy(d => d.Code, StringComparer.OrdinalIgnoreCase)
            .Select(d => new { d.Code, d.Name, category = d.CategoryName, tables = d.Tables.Count }));
        api.MapGet("/diagrams/{code}", (string code) => store.Diagram(code) is { } d ? Results.Json(d, ModelStore.Json) : Results.NotFound());
        api.MapPut("/diagrams/{code}", (string code, DiagramDef d, bool? create) =>
        {
            if (!validCode.IsMatch(code)) return Invalid();
            var existing = store.Diagram(code);
            if (create == true && existing != null) return Results.Conflict($"Le diagramme {existing.Code} existe déjà.");
            d.Code = existing?.Code ?? code;
            store.SaveDiagram(d);
            return Results.Ok();
        });
        api.MapPost("/diagrams/{code}/rename", (string code, string to) =>
        {
            if (store.Diagram(code) is not { } d) return Results.NotFound();
            if (!validCode.IsMatch(to)) return Invalid();
            if (!code.Equals(to, StringComparison.OrdinalIgnoreCase) && store.Diagram(to) != null) return Results.Conflict($"Le diagramme {to} existe déjà.");
            store.RenameDiagram(d.Code, to);
            return Results.Ok();
        });
        api.MapDelete("/diagrams/{code}", (string code) =>
        {
            if (store.Diagram(code) is not { } d) return Results.NotFound();
            store.DeleteDiagram(d.Code);
            return Results.Ok();
        });

        api.MapGet("/diagrams/{code}/versions", (string code) =>
            Results.Json(store.Versions.List(code).Select(v => new { v.Version, v.Date, v.Comment, tables = v.Diagram.Tables.Count }), ModelStore.Json));
        api.MapGet("/diagrams/{code}/versions/{version}", (string code, string version) =>
            store.Versions.Get(code, version) is { } v ? Results.Json(v.Diagram, ModelStore.Json) : Results.NotFound());
        api.MapPost("/diagrams/{code}/versions", (string code, string? comment) =>
            store.Diagram(code) is { } d ? Results.Json(new { store.Versions.Add(d, comment ?? "").Version }, ModelStore.Json) : Results.NotFound());
        api.MapDelete("/diagrams/{code}/versions/{version}", (string code, string version) => { store.Versions.Delete(code, version); return Results.Ok(); });

        api.MapGet("/tables", (string? q, string? schema) =>
        {
            var terms = (q ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var all = store.Tables
                .Where(t => string.IsNullOrEmpty(schema) || t.Schema.Equals(schema, StringComparison.OrdinalIgnoreCase))
                .Where(t => terms.All(w => (t.Id + " " + t.Label).Contains(w, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(t => terms.Length > 0 && t.Code.StartsWith(terms[0], StringComparison.OrdinalIgnoreCase))
                .ThenBy(t => t.Code).ThenBy(t => t.Schema).ToList();
            return new { total = all.Count, items = all.Take(200).Select(t => new { t.Id, t.Code, t.Schema, t.Label }) };
        });
        api.MapGet("/schemas", () => store.Schemas);
        // dessin : détail des tables demandées
        api.MapPost("/views", (string[] ids) => ids.Select(store.Table).OfType<TableDef>().Select(TableView.Of));
        // tables liées par clé étrangère à celles données (référencées, puis qui référencent)
        api.MapPost("/related", (string[] ids) =>
        {
            var have = ids.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var sources = ids.Select(store.Table).OfType<TableDef>().ToList();
            var up = sources.SelectMany(t => t.ForeignKeys.Select(f => f.ParentId)).Select(store.Table).OfType<TableDef>();
            var down = sources.SelectMany(t => store.ReferencedBy(t.Id).Select(x => x.Child));
            return up.Select(t => (t, dir: "up")).Concat(down.Select(t => (t, dir: "down")))
                .Where(x => !have.Contains(x.t.Id)).DistinctBy(x => x.t.Id)
                .Select(x => new { x.t.Id, x.t.Code, x.t.Schema, x.t.Label, x.dir });
        });
    }
}
