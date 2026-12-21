namespace Schemathena.Core;

/// <summary>
/// Stockage de SchemAthena : des documents texte rangés par collection et par clé.
/// Une base de données (SQLite aujourd'hui) ou un dossier de fichiers l'implémentent ; une autre base n'a que ces cinq méthodes à fournir.
/// </summary>
public interface IDocumentStore
{
    /// <summary>Documents d'une collection dont la clé commence par le préfixe (casse indifférente).</summary>
    IEnumerable<Document> All(string collection, string prefix = "");
    string? Get(string collection, string key);
    void Put(string collection, string key, string content);
    void Delete(string collection, string key);
    /// <summary>Exécute les écritures en une seule transaction quand le stockage le permet.</summary>
    void Batch(Action action);
}

public record Document(string Key, string Content);

public static class Collections
{
    public const string Tables = "tables", Diagrams = "diagrams", DiagramVersions = "diagram-versions", Versions = "versions", Ignore = "ignore", Settings = "settings";
    /// <summary>Réglages admis dans la collection Settings (un fichier « nom.json » chacun).</summary>
    public static readonly string[] SettingNames = { SchemaNames.Setting, Conventions.Setting, VersionFormat.Setting };
    public static readonly string[] All = { Tables, Diagrams, DiagramVersions, Versions, Ignore, Settings };
}

/// <summary>
/// Correspondance entre un document et un fichier d'échange (dossier ou archive zip), au format « model/ » :
/// tables/SCHEMA/TABLE.json, diagrams/CODE.json, diagram-versions/CODE/VERSION.json, versions/VERSION.json, ignore/SCHEMA.txt, et les réglages schema-names.json, conventions.json et version-format.json.
/// </summary>
public static class DocumentPaths
{
    public static string Safe(string s) => s is "." or ".." ? "_" : string.Concat(s.Select(c => c is '/' or '\\' || Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

    public static string ToPath(string collection, string key)
    {
        var parts = key.Split('/').Select(Safe);
        if (collection == Collections.Settings) return Safe(key) + ".json";
        return collection + "/" + string.Join("/", parts) + (collection == Collections.Ignore ? ".txt" : ".json");
    }

    /// <summary>Inverse de ToPath ; false pour un fichier qui ne fait pas partie du format.</summary>
    public static bool TryParse(string path, out string collection, out string key)
    {
        var p = path.Replace('\\', '/').TrimStart('/').Split('/');
        collection = ""; key = "";
        if (p.Length == 1 && Collections.SettingNames.FirstOrDefault(n => p[0].Equals(n + ".json", StringComparison.OrdinalIgnoreCase)) is { } setting) { collection = Collections.Settings; key = setting; return true; }
        var depth = p[0] switch { Collections.Tables or Collections.DiagramVersions => 3, Collections.Diagrams or Collections.Versions or Collections.Ignore => 2, _ => 0 };
        if (depth == 0 || p.Length != depth || p.Any(x => x is "" or "..")) return false;
        var ext = p[0] == Collections.Ignore ? ".txt" : ".json";
        if (!p[^1].EndsWith(ext, StringComparison.OrdinalIgnoreCase)) return false;
        collection = p[0]; key = string.Join("/", p[1..])[..^ext.Length];
        return true;
    }
}
