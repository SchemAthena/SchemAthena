using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Schemathena.Core;

public class ChangeItem
{
    public string Kind { get; set; } = "table";        // table | diagram
    public string Id { get; set; } = "";               // SCHEMA.TABLE ou code du diagramme
    public string Op { get; set; } = "modified";       // added | removed | modified
    public int Columns { get; set; }                   // nombre de colonnes (table ajoutée)
    public List<string> Lines { get; set; } = new();   // « + … », « - … », « ~ … »
}

/// <summary>Une version du modèle : numéro AA.SS.N (année, semaine ISO, n° dans la semaine) ou nom libre (ex. Init), commentaire, et ce qui a changé depuis la version précédente.</summary>
public class ChangeEntry
{
    public string Version { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Now;
    public string Comment { get; set; } = "";
    public bool Initial { get; set; }                  // première version : état de départ, pas de détail
    public int Tables { get; set; }                    // taille du modèle à cette version
    public int Diagrams { get; set; }
    public List<ChangeItem> Items { get; set; } = new();
}

/// <summary>État complet du modèle à un instant (sert de référence pour calculer le delta de la version suivante).</summary>
public class Snapshot
{
    public string Version { get; set; } = "";
    public DateTime Date { get; set; }
    public List<TableDef> Tables { get; set; } = new();
    public List<DiagramDef> Diagrams { get; set; } = new();

    [System.Text.Json.Serialization.JsonIgnore]
    public List<TableDef> Ignored { get; } = new();

    public static Snapshot Of(ModelStore s) => new Snapshot
    {
        Tables = s.Tables.OrderBy(t => t.Id).ToList(),
        // positions inutiles pour comparer : on ne garde que les identifiants de tables
        Diagrams = s.Diagrams.OrderBy(d => d.Code).Select(d => new DiagramDef { Code = d.Code, Name = d.Name, Category = d.Category, Links = d.Links, Shapes = d.Shapes, Tables = d.Tables.Select(t => new DiagramTable { Id = t.Id }).ToList() }).ToList(),
    }.Without(s.Ignore);

    /// <summary>Met les tables ignorées à part : les retirer du modèle n'est pas une suppression.</summary>
    public Snapshot Without(IgnoreList ignore)
    {
        Ignored.AddRange(Tables.Where(t => ignore.Matches(t.Schema, t.Code)));
        Tables.RemoveAll(Ignored.Contains);
        foreach (var d in Diagrams) d.Tables.RemoveAll(t => t.Id.Split('.', 2) is [var schema, var code] && ignore.Matches(schema, code));
        return this;
    }

    public Dictionary<string, TableDef> TableMap() => Tables.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, DiagramDef> DiagramMap() => Diagrams.ToDictionary(d => d.Code, StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// Versions du modèle : un document par version (ce qui a changé depuis la précédente), plus « baseline »
/// (état du modèle à la dernière version, référence du prochain delta). Le journal lisible est produit à la demande.
/// </summary>
public class ChangeLog
{
    public const string BaselineKey = "baseline";
    private static readonly Regex VersionName = new(@"^[A-Za-z0-9][A-Za-z0-9._-]*$");
    private static readonly JsonSerializerOptions Compact = new(ModelStore.Json) { WriteIndented = false };
    private readonly IDocumentStore _documents;
    private readonly object _lock = new();

    public ChangeLog(IDocumentStore documents) => _documents = documents;

    /// <summary>Versions, de la plus récente à la plus ancienne.</summary>
    public List<ChangeEntry> All()
    {
        lock (_lock)
        {
            var l = new List<ChangeEntry>();
            foreach (var d in _documents.All(Collections.Versions))
            {
                if (d.Key.Equals(BaselineKey, StringComparison.OrdinalIgnoreCase)) continue;
                try { if (JsonSerializer.Deserialize<ChangeEntry>(d.Content, ModelStore.Json) is { } entry) { entry.Version = d.Key; l.Add(entry); } }
                catch (JsonException) { /* document illisible : ignoré */ }
            }
            return l.OrderByDescending(x => x.Date).ToList();
        }
    }

    public IEnumerable<(ChangeEntry Entry, ChangeItem Item)> ForItem(string kind, string id) =>
        All().SelectMany(e => e.Items.Where(i => i.Kind == kind && i.Id.Equals(id, StringComparison.OrdinalIgnoreCase)).Select(i => (e, i)));

    public static bool IsVersionName(string v) => VersionName.IsMatch(v) && !v.Equals(BaselineKey, StringComparison.OrdinalIgnoreCase);

    /// <summary>Prochain numéro selon le réglage « version-format » (par défaut AA.SS.N : année, semaine ISO, n° dans la semaine, ex. 26.51.1).</summary>
    public string NextVersion(DateTime now) => NextVersion(VersionFormat.Current.Format, now);

    public string NextVersion(string format, DateTime now) => VersionFormat.Next(format, now, _documents.All(Collections.Versions).Select(d => d.Key));

    /// <summary>Seule la version la plus récente peut être supprimée (la première aussi, quand il ne reste qu'elle).</summary>
    public static bool CanDelete(IReadOnlyList<ChangeEntry> newestFirst, string version) =>
        newestFirst.Count > 0 && newestFirst[0].Version.Equals(version, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Supprime la version la plus récente sans perdre ce qu'elle décrit : ses changements sont rattachés à la précédente,
    /// qui redevient la référence du prochain delta. S'il n'en reste aucune, la prochaine version repartira de l'état actuel
    /// comme version initiale. Le modèle lui-même n'est jamais touché.
    /// </summary>
    /// <returns>La version qui reçoit les changements, ou null s'il n'en reste aucune.</returns>
    /// <exception cref="KeyNotFoundException">Version inconnue.</exception>
    /// <exception cref="InvalidOperationException">Ce n'est pas la dernière version.</exception>
    public string? Delete(string version)
    {
        lock (_lock)
        {
            var all = All();   // de la plus récente à la plus ancienne
            if (!all.Any(e => e.Version.Equals(version, StringComparison.OrdinalIgnoreCase)))
                throw new KeyNotFoundException(Texts.Tr("err.versionUnknown", version));
            if (!CanDelete(all, version))
                throw new InvalidOperationException(Texts.Tr("err.versionNotLast", version, all[0].Version));
            if (all.Count == 1)
            {
                _documents.Batch(() => { _documents.Delete(Collections.Versions, all[0].Version); _documents.Delete(Collections.Versions, BaselineKey); });
                return null;
            }
            var (victim, heir) = (all[0], all[1]);
            if (!heir.Initial) heir.Items = Merge(heir.Items, victim.Items);
            heir.Tables = victim.Tables; heir.Diagrams = victim.Diagrams;
            _documents.Batch(() =>
            {
                _documents.Delete(Collections.Versions, victim.Version);
                _documents.Put(Collections.Versions, heir.Version, JsonSerializer.Serialize(heir, ModelStore.Json));
                // la référence du prochain delta reste l'état de la version supprimée ; elle prend le nom de celle qui hérite
                if (_documents.Get(Collections.Versions, BaselineKey) is { } json && JsonSerializer.Deserialize<Snapshot>(json, ModelStore.Json) is { } baseline)
                {
                    baseline.Version = heir.Version;
                    _documents.Put(Collections.Versions, BaselineKey, JsonSerializer.Serialize(baseline, Compact));
                }
            });
            return heir.Version;
        }
    }

    /// <summary>Enchaîne deux deltas successifs : une table ajoutée puis supprimée disparaît, deux modifications s'additionnent…</summary>
    public static List<ChangeItem> Merge(List<ChangeItem> before, List<ChangeItem> after)
    {
        static string Key(ChangeItem i) => i.Kind + "|" + i.Id.ToUpperInvariant();
        var result = before.Select(i => new ChangeItem { Kind = i.Kind, Id = i.Id, Op = i.Op, Columns = i.Columns, Lines = new(i.Lines) }).ToList();
        foreach (var b in after)
        {
            var a = result.FirstOrDefault(x => Key(x) == Key(b));
            if (a == null) { result.Add(b); continue; }
            var gone = b.Op is "removed" or "ignored";
            switch (a.Op)
            {
                case "added" when gone: result.Remove(a); break;                                        // apparue puis disparue
                case "added": if (b.Columns > 0) a.Columns = b.Columns; break;                          // reste « ajoutée »
                case "removed" or "ignored" when !gone: a.Op = "modified"; a.Columns = 0; a.Lines = new(b.Lines); break;   // retirée puis revenue
                case "modified" when !gone: a.Lines.AddRange(b.Lines); break;
                default: a.Op = b.Op; a.Columns = b.Columns; a.Lines = new(b.Lines); break;
            }
        }
        return result;
    }

    public bool Exists(string version) => _documents.Get(Collections.Versions, version) != null;

    public Snapshot? Baseline() => _documents.Get(Collections.Versions, BaselineKey) is { } json
        ? JsonSerializer.Deserialize<Snapshot>(json, ModelStore.Json)?.Without(IgnoreList.Load(_documents))
        : null;

    public static ModelChanges Compare(Snapshot before, Snapshot now)
    {
        var c = ModelDiff.Compare(before.TableMap(), now.TableMap(), before.DiagramMap(), now.DiagramMap());
        c.Ignored = before.Ignored.OrderBy(t => t.Id).ToList();
        return c;
    }

    /// <summary>Écrit la version (delta) et la nouvelle référence.</summary>
    public void Commit(ChangeEntry e, Snapshot now)
    {
        lock (_lock)
        {
            now.Version = e.Version; now.Date = e.Date;
            _documents.Batch(() =>
            {
                _documents.Put(Collections.Versions, e.Version, JsonSerializer.Serialize(e, ModelStore.Json));
                _documents.Put(Collections.Versions, BaselineKey, JsonSerializer.Serialize(now, Compact));
            });
        }
    }

    public static List<ChangeItem> ToItems(ModelChanges c)
    {
        var l = new List<ChangeItem>();
        l.AddRange(c.Added.Select(t => new ChangeItem { Id = t.Id, Op = "added", Columns = t.Columns.Count }));
        l.AddRange(c.Removed.Select(t => new ChangeItem { Id = t.Id, Op = "removed", Columns = t.Columns.Count }));
        l.AddRange(c.Ignored.Select(t => new ChangeItem { Id = t.Id, Op = "ignored", Columns = t.Columns.Count }));
        l.AddRange(c.Modified.Select(m => new ChangeItem { Id = m.Id, Op = "modified", Lines = m.Lines }));
        l.AddRange(c.DiagramsAdded.Select(d => new ChangeItem { Kind = "diagram", Id = d.Code, Op = "added", Columns = d.Tables.Count }));
        l.AddRange(c.DiagramsRemoved.Select(d => new ChangeItem { Kind = "diagram", Id = d.Code, Op = "removed" }));
        l.AddRange(c.DiagramsModified.Select(m => new ChangeItem { Kind = "diagram", Id = m.Id, Op = "modified", Lines = m.Lines }));
        return l;
    }

    // bloc "diff" : les signes + / - / ~ restent visibles (en liste Markdown ils devenaient des puces) et GitLab colore les lignes
    static void DiffBlock(StringBuilder sb, List<string> lines)
    {
        if (lines.Count == 0) return;
        sb.AppendLine("```diff");
        foreach (var x in lines) sb.AppendLine(Texts.Expand(x));
        sb.AppendLine("```\n");
    }

    // compteur signé en code inline (`+8`) : lisible en Markdown, coloré par la page Historique
    static string N(string sign, List<ChangeItem> l, string op) => $"`{sign}{l.Count(i => i.Op == op)}`";

    public static string Markdown(List<ChangeEntry> entries)
    {
        var sb = new StringBuilder($"# {Texts.Tr("log.title")}\n\n_{Texts.Tr("log.generated")}_\n");
        foreach (var e in entries)
        {
            sb.AppendLine($"\n## {e.Version} — {e.Date:yyyy-MM-dd HH:mm}{(e.Comment != "" ? " — " + e.Comment : "")}\n");
            if (e.Initial) { sb.AppendLine(Texts.Tr("log.initial", e.Tables, e.Diagrams) + "\n"); continue; }
            var t = e.Items.Where(i => i.Kind == "table").ToList(); var d = e.Items.Where(i => i.Kind == "diagram").ToList();
            var parts = new List<string>();
            if (t.Count > 0) parts.Add(Texts.Tr("log.tables", N("+", t, "added"), N("-", t, "removed"), N("~", t, "modified"), N("=", t, "ignored")));
            if (d.Count > 0) parts.Add(Texts.Tr("log.diagrams", N("+", d, "added"), N("-", d, "removed"), N("~", d, "modified")));
            sb.AppendLine((parts.Count == 0 ? Texts.Tr("log.noChange") : string.Join(" · ", parts)) + " " + Texts.Tr("log.total", e.Tables, e.Diagrams) + "\n");
            // une ligne par table, comme les écarts : + ajoutée, - supprimée, ~ ignorée
            var sign = new Dictionary<string, string> { ["added"] = "+ ", ["removed"] = "- ", ["ignored"] = "~ " };
            var simple = t.Where(i => sign.ContainsKey(i.Op)).OrderBy(i => "+-~".IndexOf(sign[i.Op][0])).ThenBy(i => i.Id)
                .Select(i => sign[i.Op] + Texts.Tr("diff.table") + " " + i.Id + (i.Op == "ignored" ? " " + Texts.Tr("log.ignoredSuffix") : "")).ToList();
            if (simple.Count > 0) DiffBlock(sb, simple);
            foreach (var i in t.Where(i => i.Op == "modified")) { sb.AppendLine($"**~ {i.Id}**\n"); DiffBlock(sb, i.Lines); }
            foreach (var i in d)
            {
                sb.AppendLine($"**{(i.Op == "added" ? "+" : i.Op == "removed" ? "−" : "~")} {Texts.Tr("common.diagram")} {i.Id}** — {Texts.Tr("log.diagram." + (i.Op is "added" or "removed" ? i.Op : "modified"))}\n");
                DiffBlock(sb, i.Lines);
            }
        }
        return sb.ToString();
    }
}
