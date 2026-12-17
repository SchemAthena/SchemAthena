using System.Text.RegularExpressions;

namespace Schemathena.Core;

/// <summary>Saisie d'une table : création, modification (avec renommage) et suppression.</summary>
public static class TableEditing
{
    private static readonly Regex Name = new(@"^[\p{L}\p{N}_$#]{1,128}$");

    private static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    /// <param name="originalId">SCHEMA.TABLE modifiée ; null pour une création.</param>
    /// <param name="renamed">Colonnes renommées : ancien code → nouveau.</param>
    public static TableDef Save(ModelStore store, string? originalId, TableDef input, Dictionary<string, string>? renamed)
    {
        var old = originalId == null ? null : store.Table(originalId) ?? throw new ArgumentException($"Table introuvable : {originalId}");
        input.Schema = input.Schema.Trim().ToUpperInvariant();
        input.Code = input.Code.Trim();
        foreach (var (value, was, what) in new[] { (input.Schema, old?.Schema, "Schéma"), (input.Code, old?.Code, "Code de table") })
            if ((was == null || !Same(value, was)) && !Name.IsMatch(value))
                throw new ArgumentException($"{what} invalide : « {value} » (lettres, chiffres, _ $ #).");
        if (store.Table(input.Id) is { } other && (old == null || !Same(other.Id, old.Id)))
            throw new ArgumentException($"La table {other.Id} existe déjà.");

        foreach (var c in input.Columns) { c.Code = c.Code.Trim(); c.Type = c.Type.Trim(); }
        if (input.Columns.Any(c => c.Code == "")) throw new ArgumentException("Une colonne n'a pas de code.");
        if (input.Columns.GroupBy(c => c.Code, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1) is { } dup)
            throw new ArgumentException($"Colonne en double : {dup.Key}.");

        var codes = input.Columns.Select(c => c.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var map = new Dictionary<string, string>(renamed ?? new(), StringComparer.OrdinalIgnoreCase);
        string Col(string c) => map.GetValueOrDefault(c, c);
        input.Pk = input.Pk.Where(codes.Contains).ToList();
        foreach (var c in input.Columns.Where(c => input.Pk.Contains(c.Code))) c.Mandatory = true;
        // les index ne sont pas saisis : on les suit (renommage) et on retire les colonnes disparues
        input.Indexes = (old?.Indexes ?? new()).Select(i => new IndexDef { Name = i.Name, Unique = i.Unique, Columns = i.Columns.Select(Col).Where(codes.Contains).ToList() })
            .Where(i => i.Columns.Count > 0).ToList();
        foreach (var f in input.ForeignKeys)
        {
            f.ParentSchema = f.ParentSchema.Trim().ToUpperInvariant();
            f.ParentTable = f.ParentTable.Trim();
            if (f.ParentSchema == "" || f.ParentTable == "") throw new ArgumentException("Une clé étrangère n'a pas de table référencée (SCHEMA.TABLE).");
            if (f.Columns.Count == 0 || f.Columns.Any(c => !codes.Contains(c.Child) || c.Parent.Trim() == ""))
                throw new ArgumentException($"Clé étrangère vers {f.ParentId} : colonnes à compléter (autant de colonnes locales que de colonnes référencées).");
            if (f.Name.Trim() == "") f.Name = $"FK_{input.Code}_{f.ParentTable}";
            // clé sur la table elle-même : elle suit son renommage
            if (old != null && Same(f.ParentId, old.Id)) { f.ParentSchema = input.Schema; f.ParentTable = input.Code; foreach (var c in f.Columns) c.Parent = Col(c.Parent); }
        }
        input.Manual = old?.Manual ?? true;

        store.Batch(() =>
        {
            if (old != null)
            {
                var moved = !Same(old.Id, input.Id);
                // clés des autres tables qui pointent ici
                foreach (var (child, _) in store.ReferencedBy(old.Id).ToList().DistinctBy(x => x.Child.Id))
                {
                    var changed = false;
                    foreach (var f in child.ForeignKeys.Where(f => Same(f.ParentId, old.Id)))
                    {
                        if (moved) { f.ParentSchema = input.Schema; f.ParentTable = input.Code; changed = true; }
                        foreach (var c in f.Columns.Where(c => map.ContainsKey(c.Parent))) { c.Parent = Col(c.Parent); changed = true; }
                    }
                    // une clé vers une colonne supprimée n'a plus de sens
                    var gone = old.Columns.Select(c => Col(c.Code)).Where(c => !codes.Contains(c)).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    changed |= child.ForeignKeys.RemoveAll(f => Same(f.ParentId, input.Id) && f.Columns.Any(c => gone.Contains(c.Parent))) > 0;
                    if (changed) store.SaveTable(child);
                }
                if (moved) { Retarget(store, old.Id, input.Id); store.RemoveTable(old.Id); }
                else if (old.Code != input.Code) store.RemoveTable(old.Id);   // changement de casse seul
            }
            store.SaveTable(input);
        });
        return input;
    }

    /// <summary>Supprime la table, la retire des diagrammes et retire les clés des autres tables qui la référencent.</summary>
    public static void Delete(ModelStore store, string id)
    {
        var table = store.Table(id) ?? throw new ArgumentException($"Table introuvable : {id}");
        store.Batch(() =>
        {
            foreach (var (child, _) in store.ReferencedBy(table.Id).ToList().DistinctBy(x => x.Child.Id))
                if (child.ForeignKeys.RemoveAll(f => Same(f.ParentId, table.Id)) > 0) store.SaveTable(child);
            store.DeleteTable(table.Id);
        });
    }

    /// <summary>Nouvel identifiant d'une table dans les diagrammes (positions et réglages de liens conservés).</summary>
    public static void Retarget(ModelStore store, string from, string to)
    {
        foreach (var d in store.Diagrams.ToList())
        {
            var changed = false;
            foreach (var t in d.Tables.Where(t => Same(t.Id, from))) { t.Id = to; changed = true; }
            foreach (var l in d.Links ?? new())
            {
                if (!Same(l.From, from) && !Same(l.To, from)) continue;
                if (Same(l.From, from)) l.From = to;
                if (Same(l.To, from)) l.To = to;
                if (l.Fk) l.Id = $"fk:{l.From}>{l.To}" + (l.Id.IndexOf('#') is var i and >= 0 ? l.Id[i..] : "");
                changed = true;
            }
            if (changed) store.SaveDiagram(d);
        }
    }
}
