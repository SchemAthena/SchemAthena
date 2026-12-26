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
