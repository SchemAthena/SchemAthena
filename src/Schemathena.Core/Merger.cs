using System.Text.Json;

namespace Schemathena.Core;

public class SchemaReport
{
    public string Source = "", Owner = "";   // nom demandé, schéma du modèle
    public bool Unreadable;           // aucune table visible : schéma laissé tel quel
    public int InModel, InDb;
    public List<string> Added = new(), Removed = new(), Excluded = new(), Ignored = new();   // Ignored : en base ou dans le modèle, listées dans la liste d’exclusion
    public int IgnoredRemoved;        // dont retirées du modèle par cette synchro
    public Dictionary<string, List<string>> Changed = new(StringComparer.OrdinalIgnoreCase);
    public int OtherUpdates;          // commentaires repris de la base, ordre des colonnes…
    public bool Pruned;               // tables absentes supprimées (ou à supprimer, en simulation)
}

/// <summary>
/// Fusionne la structure lue en base dans le dépôt de modèle.
/// La base fait foi pour la structure (colonnes, types, null, PK, index, FK) ;
/// libellés, commentaires saisis et valeurs par défaut du modèle sont conservés.
/// Un commentaire de la base ne sert qu'à renseigner un commentaire vide.
/// </summary>
public static class Merger
{
    static string Json(TableDef t) => JsonSerializer.Serialize(t, ModelStore.Json);
    static TableDef Clone(TableDef t) => JsonSerializer.Deserialize<TableDef>(Json(t), ModelStore.Json)!;

    public static SchemaReport Apply(ModelStore store, string owner, Dictionary<string, TableDef> db, IgnoreList ignore, List<string> ignoredInDb, bool dryRun, bool prune)
    {
        if (db.Count == 0) prune = false;   // rien de lu : on ne supprime rien
        var rep = new SchemaReport { Owner = SchemaNames.Normalize(owner), InDb = db.Count, Pruned = prune };
        rep.Ignored.AddRange(ignoredInDb);
        var existing = store.Tables.Where(t => t.Schema.Equals(SchemaNames.Normalize(owner), StringComparison.OrdinalIgnoreCase)).ToDictionary(t => t.Code, StringComparer.OrdinalIgnoreCase);
        rep.InModel = existing.Count;

        foreach (var code in existing.Keys.Where(TableFilter.IsExcluded).Order().ToList())
        {
            rep.Excluded.Add(code);
            if (!dryRun) store.DeleteTable(existing[code].Id);
            existing.Remove(code);
        }
        // tables ignorées (liste d’exclusion du schéma) : retirées du modèle et de ses diagrammes
        foreach (var code in existing.Keys.Where(c => ignore.Matches(rep.Owner, c)).Order().ToList())
        {
            if (!rep.Ignored.Contains(code, StringComparer.OrdinalIgnoreCase)) rep.Ignored.Add(code);
            rep.IgnoredRemoved++;
            if (!dryRun) store.DeleteTable(existing[code].Id);
            existing.Remove(code);
        }
        rep.InModel = existing.Count;

        foreach (var code in db.Keys.Where(c => !existing.ContainsKey(c)).Order())
        {
            rep.Added.Add(code);
            if (!dryRun) store.SaveTable(db[code]);
        }
        foreach (var code in existing.Keys.Where(c => !db.ContainsKey(c) && !existing[c].Manual).Order())
        {
            rep.Removed.Add(code);
            if (prune && !dryRun) store.DeleteTable(existing[code].Id);
        }
        foreach (var code in existing.Keys.Where(db.ContainsKey).Order())
        {
            var real = existing[code]; var work = dryRun ? Clone(real) : real;
            var before = Json(work);
            var diffs = ModelDiff.Structure(work, db[code]);
            Merge(work, db[code]);
            if (Json(work) == before) continue;
            if (!dryRun) store.SaveTable(work);
            if (diffs.Count > 0) rep.Changed[code] = diffs.Select(Texts.Expand).ToList(); else rep.OtherUpdates++;
        }
        return rep;
    }

    static void Merge(TableDef e, TableDef d)
    {
        var old = e.Columns.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
        e.Columns = d.Columns.Select(dc => old.TryGetValue(dc.Code, out var o)
            ? new ColumnDef { Code = dc.Code, Type = dc.Type, Mandatory = dc.Mandatory, Label = o.Label, Default = o.Default, Comment = o.Comment != "" ? o.Comment : dc.Comment }
            : dc).ToList();
        e.Pk = d.Pk; e.Indexes = d.Indexes; e.ForeignKeys = d.ForeignKeys;
        if (e.Comment == "") e.Comment = d.Comment;
    }
}
