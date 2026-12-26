using System.Text.Json;

namespace Schemathena.Core;

/// <summary>
/// Le modèle (tables et diagrammes), chargé en mémoire au démarrage ; chaque modification est écrite aussitôt dans le stockage.
/// </summary>
public class ModelStore
{
    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // accents lisibles dans les exports
    };

    private readonly object _lock = new();
    private Dictionary<string, TableDef> _tables = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, DiagramDef> _diagrams = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, List<(TableDef Child, ForeignKeyDef Fk)>> _referencedBy = new(StringComparer.OrdinalIgnoreCase);

    public IDocumentStore Documents { get; }
    public ChangeLog Log { get; }
    public DiagramVersions Versions => new(Documents);
    public IgnoreList Ignore => IgnoreList.Load(Documents);
    public ModelStore(IDocumentStore documents) { Documents = documents; Log = new ChangeLog(documents); Load(); }

    public IReadOnlyCollection<TableDef> Tables => _tables.Values;
    public IReadOnlyCollection<DiagramDef> Diagrams => _diagrams.Values;
    public IEnumerable<string> Schemas => _tables.Values.Select(t => t.Schema).Distinct().Order();

    public TableDef? Table(string id) => _tables.GetValueOrDefault(id);
    public DiagramDef? Diagram(string code) => _diagrams.GetValueOrDefault(code);

    public IReadOnlyList<(TableDef Child, ForeignKeyDef Fk)> ReferencedBy(string id) =>
        _referencedBy.TryGetValue(id, out var l) ? l : Array.Empty<(TableDef, ForeignKeyDef)>();

    public IEnumerable<DiagramDef> DiagramsOf(string tableId) => _diagrams.Values.Where(d => d.Tables.Any(t => t.Id.Equals(tableId, StringComparison.OrdinalIgnoreCase)));

    private static string TableKey(TableDef t) => t.Schema + "/" + t.Code;

    public void Load()
    {
        lock (_lock)
        {
            foreach (var setting in ModelSettings.All) setting.Load(Documents);
            var tables = new Dictionary<string, TableDef>(StringComparer.OrdinalIgnoreCase);
            foreach (var doc in Documents.All(Collections.Tables))
                if (JsonSerializer.Deserialize<TableDef>(doc.Content, Json) is { } t) tables[t.Id] = t;
            var diagrams = new Dictionary<string, DiagramDef>(StringComparer.OrdinalIgnoreCase);
            foreach (var doc in Documents.All(Collections.Diagrams))
                if (JsonSerializer.Deserialize<DiagramDef>(doc.Content, Json) is { } d) diagrams[d.Code] = d;
            _tables = tables; _diagrams = diagrams; Reindex();
        }
    }

    /// <summary>Lit tout ce qui doit être du JSON valide : une JsonException vaut mieux avant l'import qu'une base illisible après.</summary>
    private static void Check(IDocumentStore source)
    {
        static void Read<T>(IDocumentStore s, string collection)
        {
            foreach (var d in s.All(collection))
                try { _ = JsonSerializer.Deserialize<T>(d.Content, Json) ?? throw new JsonException(Texts.Tr("err.emptyDocument")); }
                catch (JsonException e) { throw new JsonException($"{collection}/{d.Key} : {e.Message}", e); }
        }
        Read<TableDef>(source, Collections.Tables);
        Read<DiagramDef>(source, Collections.Diagrams);
        Read<DiagramVersion>(source, Collections.DiagramVersions);
        foreach (var setting in ModelSettings.All)
            if (source.Get(Collections.Settings, setting.Name) is { } json) setting.Check(json);
    }

    /// <summary>Remplace (ou complète) le contenu par celui d'un autre stockage : dossier « model/ » ou archive.</summary>
    /// <exception cref="JsonException">Un document de la source est illisible ; rien n'est importé.</exception>
    public int Import(IDocumentStore source, bool replace)
    {
        Check(source);
        lock (_lock)
        {
            var n = 0;
            Documents.Batch(() =>
            {
                if (replace)
                    foreach (var c in Collections.All)
                        foreach (var d in Documents.All(c).ToList()) Documents.Delete(c, d.Key);
                n = Exchange.Copy(source, Documents);
            });
            Load();
            return n;
        }
    }

    private void Reindex()
    {
        var map = new Dictionary<string, List<(TableDef, ForeignKeyDef)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in _tables.Values)
            foreach (var fk in t.ForeignKeys)
            {
                if (fk.ParentId.Equals(t.Id, StringComparison.OrdinalIgnoreCase)) continue;
                if (!map.TryGetValue(fk.ParentId, out var l)) map[fk.ParentId] = l = new();
                l.Add((t, fk));
            }
        _referencedBy = map;
    }

    private void Write(string collection, string key, object value) => Documents.Put(collection, key, JsonSerializer.Serialize(value, value.GetType(), Json));

    /// <summary>Regroupe de nombreuses écritures (synchro, import) : une transaction, index recalculés une seule fois.</summary>
    public void Batch(Action action)
    {
        lock (_lock)
        {
            _batch++;
            try { Documents.Batch(action); }
            finally { if (--_batch == 0) Reindex(); }
        }
    }
    private int _batch;
    private void Changed() { if (_batch == 0) Reindex(); }

    public void SaveTable(TableDef t) { lock (_lock) { _tables[t.Id] = t; Write(Collections.Tables, TableKey(t), t); Changed(); } }
    /// <summary>Retire une table sans toucher aux diagrammes (renommage de schéma).</summary>
    public void RemoveTable(string id)
    {
        lock (_lock) { if (_tables.Remove(id, out var t)) { Documents.Delete(Collections.Tables, TableKey(t)); Changed(); } }
    }
    /// <summary>Supprime une table du modèle et la retire des diagrammes qui la contiennent.</summary>
    public void DeleteTable(string id)
    {
        lock (_lock)
        {
            if (!_tables.ContainsKey(id)) return;
            foreach (var d in _diagrams.Values.ToList())
                if (d.Tables.RemoveAll(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) > 0) SaveDiagram(d);
            RemoveTable(id);
        }
    }

    public void SaveDiagram(DiagramDef d) { lock (_lock) { _diagrams[d.Code] = d; Write(Collections.Diagrams, d.Code, d); } }
    /// <summary>Renomme un diagramme, ses versions et les liens des autres diagrammes vers lui.</summary>
    public void RenameDiagram(string code, string newCode)
    {
        lock (_lock)
        {
            if (!_diagrams.Remove(code, out var d)) return;
            Documents.Batch(() =>
            {
                Versions.Rename(d.Code, newCode);
                Documents.Delete(Collections.Diagrams, d.Code);
                d.Code = newCode; SaveDiagram(d);
                foreach (var other in _diagrams.Values.ToList())
                {
                    var links = other.DiagramLinks.Where(s => s.Target!.Equals(code, StringComparison.OrdinalIgnoreCase)).ToList();
                    foreach (var link in links) link.Target = newCode;
                    if (links.Count > 0) SaveDiagram(other);
                }
            });
        }
    }

    public void DeleteDiagram(string code)
    {
        lock (_lock) Documents.Batch(() => { _diagrams.Remove(code); Documents.Delete(Collections.Diagrams, code); Versions.DeleteAll(code); });
    }
}
