using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Schemathena.Components;
using Schemathena.Core;

namespace Schemathena;

/// <summary>Export du dictionnaire de données (xlsx : feuilles Tables + Colonnes ; csv : colonnes, ou tables avec vue=tables).</summary>
internal static class ExportEndpoints
{
    public static void MapExport(this IEndpointRouteBuilder app) =>
        app.MapGet("/export/dictionnaire/{fmt}", (string fmt, string? schema, string? type, string? filtre, string? table, string? vue, ModelStore store) =>
        {
            var terms = Hl.Terms(filtre);
            var cats = TableCategories.Parse(type);
            var tables = store.Tables
                .Where(t => string.IsNullOrEmpty(schema) || t.Schema.Equals(schema, StringComparison.OrdinalIgnoreCase))
                .Where(t => string.IsNullOrEmpty(table) || t.Id.Equals(table, StringComparison.OrdinalIgnoreCase))
                .Where(t => !string.IsNullOrEmpty(table) || cats.Contains(t.Category()))
                .Where(t => terms.Length == 0 || Hl.Match(t.Code + " " + t.Label + " " + t.Comment, terms))
                .OrderBy(t => t.Schema).ThenBy(t => t.Code).ToList();
            var name = Texts.Tr("xport.fileName") + (!string.IsNullOrEmpty(table) ? "-" + table : !string.IsNullOrEmpty(schema) ? "-" + schema : "") + "-" + DateTime.Now.ToString("yyyy-MM-dd");
            var cols = DictionaryExport.ColumnRows(tables); var tabs = DictionaryExport.TableRows(tables, store);
            return fmt.ToLowerInvariant() switch
            {
                "xlsx" => Results.File(DictionaryExport.Xlsx((Texts.Tr("common.tables"), DictionaryExport.TableHeaders, tabs), (Texts.Tr("common.columns"), DictionaryExport.ColumnHeaders, cols)),
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name + ".xlsx"),
                "csv" => vue == "tables"
                            ? Results.File(DictionaryExport.Csv(DictionaryExport.TableHeaders, tabs), "text/csv; charset=utf-8", name + "-tables.csv")
                            : Results.File(DictionaryExport.Csv(DictionaryExport.ColumnHeaders, cols), "text/csv; charset=utf-8", name + ".csv"),
                _ => Results.NotFound(),
            };
        });
}
