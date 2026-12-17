namespace Schemathena.Core;

public record ColumnView(string Code, string Label, string Type, bool Pk, string Kind, bool Mandatory, string Comment);
public record FkView(string Name, string Parent, List<string> Columns, List<string> ParentColumns);

/// <summary>Ce que le dessin d'un diagramme a besoin de savoir d'une table (mêmes données pour l'éditeur et le site).</summary>
public record TableView(string Id, string Schema, string Code, string Label, string Comment, bool Reference, List<ColumnView> Columns, List<FkView> Fks)
{
    public static TableView Of(TableDef t) => new(t.Id, t.Schema, t.Code, t.Label, t.Comment, t.IsReference(),
        t.Columns.Select(c => new ColumnView(c.Code, c.Label, c.Type, t.Pk.Contains(c.Code), t.Kind(c) switch { ColKind.Key => "k", ColKind.System => "s", _ => "d" }, c.Mandatory, c.Comment.Length > 200 ? c.Comment[..199] + "…" : c.Comment)).ToList(),
        t.ForeignKeys.Where(f => !f.ParentId.Equals(t.Id, StringComparison.OrdinalIgnoreCase)).Select(f => new FkView(f.Name, f.ParentId, f.Columns.Select(c => c.Child).ToList(), f.Columns.Select(c => c.Parent).ToList())).ToList());
}
