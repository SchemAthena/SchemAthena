using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Schemathena.Core;

namespace Schemathena;

/// <summary>
/// Lecture et enregistrement des diagrammes par le canevas de l'éditeur (editor.js). Par HTTP et non par le circuit Blazor :
/// le dessin en cours vit dans le navigateur et doit pouvoir être enregistré même après une coupure.
/// </summary>
internal static class EditorEndpoints
{
    public static void MapEditor(this IEndpointRouteBuilder app)
    {
        var api = app.MapProtected("/editeur/api");
        api.MapGet("/info", (ModelStore store) => new { tables = store.Tables.Count });
        api.MapPost("/reload", (ModelStore store) => { store.Load(); return Results.Ok(); });

        api.MapGet("/diagrams", (ModelStore store) => store.Diagrams.OrderBy(d => d.Code, StringComparer.OrdinalIgnoreCase)
            .Select(d => new { d.Code, d.Name, category = d.CategoryName, tables = d.Tables.Count }));
        api.MapGet("/diagrams/{code}", (string code, ModelStore store) => store.Diagram(code) is { } d ? Results.Json(d, ModelStore.Json) : Results.NotFound());
        api.MapPut("/diagrams/{code}", (string code, DiagramDef d, ModelStore store) =>
        {
            try { DiagramEditing.Save(store, code, d); return Results.Ok(); }
            catch (ArgumentException e) { return Results.Text(e.Message, statusCode: 400); }
        });
        // dessin : détail des tables demandées
        api.MapPost("/views", (string[] ids, ModelStore store) => ids.Select(store.Table).OfType<TableDef>().Select(TableView.Of));
    }
}
