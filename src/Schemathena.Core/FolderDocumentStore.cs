namespace Schemathena.Core;

/// <summary>Documents dans un dossier, au format « model/ » (lisible et versionnable avec git).</summary>
public class FolderDocumentStore(string root) : IDocumentStore
{
    public string Root { get; } = Path.GetFullPath(root);
    private string File_(string collection, string key) => Path.Combine(Root, DocumentPaths.ToPath(collection, key));

    public IEnumerable<Document> All(string collection, string prefix = "")
    {
        if (collection == Collections.Settings)
            return Collections.SettingNames.Where(n => n.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && File.Exists(File_(collection, n)))
                .Select(n => new Document(n, File.ReadAllText(File_(collection, n)))).ToList();
        var dir = Path.Combine(Root, collection);
        if (!Directory.Exists(dir)) return Array.Empty<Document>();
        var docs = new List<Document>();
        foreach (var f in Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories))
            if (DocumentPaths.TryParse(Path.GetRelativePath(Root, f), out var c, out var key) && c == collection && key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                docs.Add(new Document(key, File.ReadAllText(f)));
        return docs;
    }

    public string? Get(string collection, string key) { var f = File_(collection, key); return File.Exists(f) ? File.ReadAllText(f) : null; }

    public void Put(string collection, string key, string content)
    {
        var f = File_(collection, key);
        Directory.CreateDirectory(Path.GetDirectoryName(f)!);
        File.WriteAllText(f + ".tmp", content);
        File.Move(f + ".tmp", f, overwrite: true);
    }

    public void Delete(string collection, string key) { var f = File_(collection, key); if (File.Exists(f)) File.Delete(f); }
    public void Batch(Action action) => action();
}
