namespace Schemathena.Core;

/// <summary>Recherche des tables à placer dans un diagramme.</summary>
public static class TableSearch
{
    /// <summary>Tables dont le nom ou le libellé contient tous les mots ; celles dont le nom commence par le premier mot d'abord.</summary>
    public static List<TableDef> Find(ModelStore store, string? query, string? schema)
    {
        var words = (query ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return store.Tables
            .Where(t => string.IsNullOrEmpty(schema) || t.Schema.Equals(schema, StringComparison.OrdinalIgnoreCase))
            .Where(t => words.All(w => (t.Id + " " + t.Label).Contains(w, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(t => words.Length > 0 && t.Code.StartsWith(words[0], StringComparison.OrdinalIgnoreCase))
            .ThenBy(t => t.Code).ThenBy(t => t.Schema).ToList();
    }

    /// <summary>Tables liées à celles données (référencées, puis qui référencent), sans elles.</summary>
    public static List<RelatedTable> Related(ModelStore store, IReadOnlyCollection<string> ids)
    {
        var have = ids.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sources = ids.Select(store.Table).OfType<TableDef>().ToList();
        var up = sources.SelectMany(t => t.ForeignKeys.Select(f => f.ParentId)).Select(store.Table).OfType<TableDef>();
        var down = sources.SelectMany(t => store.ReferencedBy(t.Id).Select(x => x.Child));
        return up.Select(t => new RelatedTable(t, true)).Concat(down.Select(t => new RelatedTable(t, false)))
            .Where(x => !have.Contains(x.Table.Id)).DistinctBy(x => x.Table.Id).ToList();
    }
}
