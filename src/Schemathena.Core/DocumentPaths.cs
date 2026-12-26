namespace Schemathena.Core;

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
