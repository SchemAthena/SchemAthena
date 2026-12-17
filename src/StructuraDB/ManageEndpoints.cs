using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using StructuraDB.Core;

namespace StructuraDB;

/// <summary>Saisie des tables (création, modification, suppression), pour le site, l'éditeur et l'administration.</summary>
internal static class ManageEndpoints
{
    public record TableRequest(string? Original, TableDef Table, Dictionary<string, string>? Renamed);

    public static void MapManage(this IEndpointRouteBuilder app)
    {
        var store = app.ServiceProvider.GetRequiredService<ModelStore>();
        var api = app.MapProtected("/manage/api");

        api.MapGet("/tables", () => new
        {
            schemas = store.Schemas,
            items = store.Tables.OrderBy(t => t.Id, StringComparer.OrdinalIgnoreCase)
                .Select(t => new { t.Id, t.Schema, t.Code, t.Label, columns = t.Columns.Count, diagrams = store.DiagramsOf(t.Id).Count(), t.Manual }),
        });
        api.MapGet("/table", (string id) => store.Table(id) is { } t
            ? Results.Json(new { table = t, referencedBy = store.ReferencedBy(t.Id).Select(x => x.Child.Id).Distinct(), diagrams = store.DiagramsOf(t.Id).Select(d => d.Code) }, ModelStore.Json)
            : Results.NotFound());
        api.MapPut("/table", (TableRequest r) =>
        {
            try { return Results.Json(new { TableEditing.Save(store, r.Original, r.Table, r.Renamed).Id }, ModelStore.Json); }
            catch (ArgumentException e) { return Results.Text(e.Message, statusCode: 400); }
        });
        api.MapDelete("/table", (string id) =>
        {
            try { TableEditing.Delete(store, id); return Results.Ok(); }
            catch (ArgumentException e) { return Results.Text(e.Message, statusCode: 404); }
        });
    }
}
