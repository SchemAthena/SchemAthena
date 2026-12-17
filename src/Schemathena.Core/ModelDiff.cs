namespace Schemathena.Core;

public record TableChange(string Id, List<string> Lines);

/// <summary>Écarts entre deux états du modèle.</summary>
public class ModelChanges
{
    public List<TableDef> Added = new(), Removed = new();
    public List<TableDef> Ignored = new();   // présentes à la version précédente, ignorées depuis : pas une suppression
    public List<TableChange> Modified = new();
    public List<DiagramDef> DiagramsAdded = new(), DiagramsRemoved = new();
    public List<TableChange> DiagramsModified = new();
    public int Total => Ignored.Count + Added.Count + Removed.Count + Modified.Count + DiagramsAdded.Count + DiagramsRemoved.Count + DiagramsModified.Count;
}

/// <summary>Comparaison structurée : lignes « + », « - », « ~ » par table (structure puis libellés/commentaires), et par diagramme.</summary>
public static class ModelDiff
{
    static string Json(TableDef t) => System.Text.Json.JsonSerializer.Serialize(t, ModelStore.Json);

    public static ModelChanges Compare(IReadOnlyDictionary<string, TableDef> a, IReadOnlyDictionary<string, TableDef> b,
                                       IReadOnlyDictionary<string, DiagramDef> da, IReadOnlyDictionary<string, DiagramDef> db)
    {
        var r = new ModelChanges();
        foreach (var t in b.Values.Where(t => !a.ContainsKey(t.Id)).OrderBy(t => t.Id)) r.Added.Add(t);
        foreach (var t in a.Values.Where(t => !b.ContainsKey(t.Id)).OrderBy(t => t.Id)) r.Removed.Add(t);
        foreach (var n in b.Values.Where(t => a.ContainsKey(t.Id)).OrderBy(t => t.Id))
        {
            var lines = Table(a[n.Id], n);
            if (lines.Count > 0) r.Modified.Add(new TableChange(n.Id, lines));
        }
        foreach (var d in db.Values.Where(d => !da.ContainsKey(d.Code)).OrderBy(d => d.Code)) r.DiagramsAdded.Add(d);
        foreach (var d in da.Values.Where(d => !db.ContainsKey(d.Code)).OrderBy(d => d.Code)) r.DiagramsRemoved.Add(d);
        foreach (var n in db.Values.Where(d => da.ContainsKey(d.Code)).OrderBy(d => d.Code))
        {
            var lines = Diagram(da[n.Code], n);
            if (lines.Count > 0) r.DiagramsModified.Add(new TableChange(n.Code, lines));
        }
        return r;
    }

    /// <summary>Écarts d'une table : structure, puis libellés et commentaires.</summary>
    public static List<string> Table(TableDef e, TableDef d)
    {
        if (Json(e) == Json(d)) return new();
        var l = Structure(e, d);
        l.AddRange(Business(e, d));
        return l;
    }

    public static List<string> Diagram(DiagramDef e, DiagramDef d)
    {
        var l = new List<string>();
        if (e.Name != d.Name) l.Add($"~ {Texts.Tr("diff.name")} : {Q(e.Name)} → {Q(d.Name)}");
        var oi = e.Tables.Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var ni = d.Tables.Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var t in d.Tables.Where(t => !oi.Contains(t.Id))) l.Add("+ " + Texts.Tr("diff.table") + " " + t.Id);
        foreach (var t in e.Tables.Where(t => !ni.Contains(t.Id))) l.Add("- " + Texts.Tr("diff.table") + " " + t.Id);
        if (e.CategoryName != d.CategoryName) l.Add($"~ {Texts.Tr("diff.schema")} : {e.CategoryName} → {d.CategoryName}");
        static string Link(DiagramLink k) => $"{k.From} → {k.To}" + (string.IsNullOrEmpty(k.Label) ? "" : " " + Q(k.Label));
        var ol = (e.Links ?? new()).Where(k => !k.Fk).ToList(); var nl = (d.Links ?? new()).Where(k => !k.Fk).ToList();
        foreach (var k in nl.Where(k => ol.All(o => o.Id != k.Id))) l.Add("+ " + Texts.Tr("diff.link") + " " + Link(k));
        foreach (var k in ol.Where(k => nl.All(o => o.Id != k.Id))) l.Add("- " + Texts.Tr("diff.link") + " " + Link(k));
        var os = e.Shapes ?? new(); var ns = d.Shapes ?? new();
        foreach (var k in ns.Where(k => os.All(o => o.Id != k.Id))) l.Add($"+ {Texts.Tr("diff.element")} {k.Type} {k.Text}".TrimEnd());
        foreach (var k in os.Where(k => ns.All(o => o.Id != k.Id))) l.Add($"- {Texts.Tr("diff.element")} {k.Type} {k.Text}".TrimEnd());
        return l;
    }

    static string Q(string s) => s == "" ? Texts.Tr("diff.empty") : Texts.Tr("diff.quote", s);

    public static List<string> Business(TableDef e, TableDef d)
    {
        var l = new List<string>();
        if (e.Label != d.Label) l.Add($"~ {Texts.Tr("diff.label")} : {Q(e.Label)} → {Q(d.Label)}");
        var comments = e.Comment != d.Comment;   // résumés en une seule ligne : le détail n'apporte rien
        var oc = e.Columns.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
        foreach (var c in d.Columns)
        {
            if (!oc.TryGetValue(c.Code, out var o)) continue;
            if (o.Label != c.Label) l.Add($"~ {Texts.Tr("diff.column")} {c.Code} : {Texts.Tr("diff.label")} {Q(o.Label)} → {Q(c.Label)}");
            comments |= o.Comment != c.Comment;
            if (o.Default != c.Default) l.Add($"~ {Texts.Tr("diff.column")} {c.Code} : {Texts.Tr("diff.default")} {Q(o.Default)} → {Q(c.Default)}");
        }
        if (comments) l.Add("~ " + Texts.Tr("diff.comments"));
        return l;
    }

    /// <summary>Écarts de structure (ce que la base fait foi) : colonnes, types, null, clé primaire, index, clés étrangères.</summary>
    public static List<string> Structure(TableDef e, TableDef d)
    {
        var l = new List<string>();
        var oc = e.Columns.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
        var nc = d.Columns.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
        foreach (var c in d.Columns.Where(c => !oc.ContainsKey(c.Code))) l.Add($"+ {Texts.Tr("diff.column")} {c.Code} {c.Type}{(c.Mandatory ? " NOT NULL" : "")}");
        foreach (var c in e.Columns.Where(c => !nc.ContainsKey(c.Code))) l.Add($"- {Texts.Tr("diff.column")} {c.Code}");
        foreach (var c in d.Columns.Where(c => oc.ContainsKey(c.Code)))
        {
            var o = oc[c.Code];
            if (o.Type != c.Type) l.Add($"~ {Texts.Tr("diff.column")} {c.Code} : type {o.Type} → {c.Type}");
            if (o.Mandatory != c.Mandatory) l.Add($"~ {Texts.Tr("diff.column")} {c.Code} : {(o.Mandatory ? "NOT NULL" : "NULL")} → {(c.Mandatory ? "NOT NULL" : "NULL")}");
        }
        if (!e.Pk.SequenceEqual(d.Pk)) l.Add($"~ {Texts.Tr("diff.pk")} : ({string.Join(", ", e.Pk)}) → ({string.Join(", ", d.Pk)})");
        static string Ix(IndexDef i) => $"{(i.Unique ? "unique " : "")}({string.Join(", ", i.Columns)})";
        var oi = e.Indexes.ToDictionary(i => i.Name, StringComparer.OrdinalIgnoreCase); var ni = d.Indexes.ToDictionary(i => i.Name, StringComparer.OrdinalIgnoreCase);
        foreach (var i in d.Indexes.Where(i => !oi.ContainsKey(i.Name))) l.Add($"+ index {i.Name} {Ix(i)}");
        foreach (var i in e.Indexes.Where(i => !ni.ContainsKey(i.Name))) l.Add($"- index {i.Name}");
        foreach (var i in d.Indexes.Where(i => oi.ContainsKey(i.Name) && Ix(oi[i.Name]) != Ix(i))) l.Add($"~ index {i.Name} : {Ix(oi[i.Name])} → {Ix(i)}");
        static string Fk(ForeignKeyDef f) => $"{f.ParentId}({string.Join(", ", f.Columns.Select(c => c.Child + "→" + c.Parent))}) on delete {f.OnDelete}";
        var of = e.ForeignKeys.ToDictionary(f => f.Name, StringComparer.OrdinalIgnoreCase); var nf = d.ForeignKeys.ToDictionary(f => f.Name, StringComparer.OrdinalIgnoreCase);
        foreach (var f in d.ForeignKeys.Where(f => !of.ContainsKey(f.Name))) l.Add($"+ {Texts.Tr("diff.fk")} {f.Name} → {Fk(f)}");
        foreach (var f in e.ForeignKeys.Where(f => !nf.ContainsKey(f.Name))) l.Add($"- {Texts.Tr("diff.fk")} {f.Name}");
        foreach (var f in d.ForeignKeys.Where(f => of.ContainsKey(f.Name) && Fk(of[f.Name]) != Fk(f))) l.Add($"~ {Texts.Tr("diff.fk")} {f.Name} : {Fk(of[f.Name])} → {Fk(f)}");
        return l;
    }
}
