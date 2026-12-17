using System.IO.Compression;
using System.Text;

namespace Schemathena.Core;

/// <summary>Documents en mémoire (lecture d'une archive, tests).</summary>
public class MemoryDocumentStore : IDocumentStore
{
    private readonly Dictionary<(string, string), Document> _docs = new();
    private static (string, string) Id(string collection, string key) => (collection, key.ToUpperInvariant());

    public IEnumerable<Document> All(string collection, string prefix = "") =>
        _docs.Where(d => d.Key.Item1 == collection && d.Key.Item2.StartsWith(prefix.ToUpperInvariant())).Select(d => d.Value).ToList();
    public string? Get(string collection, string key) => _docs.GetValueOrDefault(Id(collection, key))?.Content;
    public void Put(string collection, string key, string content) => _docs[Id(collection, key)] = new(key, content);
    public void Delete(string collection, string key) => _docs.Remove(Id(collection, key));
    public void Batch(Action action) => action();
}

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

/// <summary>Échange complet du contenu entre stockages (dossier, archive zip, base).</summary>
public static class Exchange
{
    public static int Copy(IDocumentStore from, IDocumentStore to)
    {
        var n = 0;
        to.Batch(() =>
        {
            foreach (var c in Collections.All)
                foreach (var d in from.All(c)) { to.Put(c, d.Key, d.Content); n++; }
        });
        return n;
    }

    public static byte[] Zip(IDocumentStore from)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            void Add(string path, string content)
            {
                using var w = new StreamWriter(zip.CreateEntry(path, CompressionLevel.Optimal).Open(), new UTF8Encoding(false));
                w.Write(content);
            }
            foreach (var c in Collections.All)
                foreach (var d in from.All(c)) Add(DocumentPaths.ToPath(c, d.Key), d.Content);
            Add("CHANGELOG.md", ChangeLog.Markdown(new ChangeLog(from).All()));
        }
        return ms.ToArray();
    }

    /// <summary>Lit une archive au format « model/ » (éventuellement rangée dans un sous-dossier « model/ »).</summary>
    public static MemoryDocumentStore Unzip(Stream stream)
    {
        var store = new MemoryDocumentStore();
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        foreach (var e in zip.Entries)
        {
            var path = e.FullName.Replace('\\', '/');
            if (path.StartsWith("model/", StringComparison.OrdinalIgnoreCase)) path = path["model/".Length..];
            if (!DocumentPaths.TryParse(path, out var c, out var key)) continue;
            using var r = new StreamReader(e.Open());
            store.Put(c, key, r.ReadToEnd());
        }
        return store;
    }
}
