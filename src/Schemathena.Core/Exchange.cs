using System.IO.Compression;
using System.Text;

namespace Schemathena.Core;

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
