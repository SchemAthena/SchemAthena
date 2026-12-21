using System.Text.Json;

namespace Schemathena.Core;

public class DiagramVersion
{
    public string Version { get; set; } = "";
    public DateTime Date { get; set; }
    public string Comment { get; set; } = "";
    public DiagramDef Diagram { get; set; } = new();
}

/// <summary>Versions d'un diagramme : une copie complète par version, clé CODE/numéro (réglage « version-format »).</summary>
public class DiagramVersions(IDocumentStore documents)
{
    private IEnumerable<Document> Docs(string code) => documents.All(Collections.DiagramVersions, code + "/");

    /// <summary>De la plus récente à la plus ancienne.</summary>
    public List<DiagramVersion> List(string code) => Docs(code)
        .Select(d => JsonSerializer.Deserialize<DiagramVersion>(d.Content, ModelStore.Json)!)
        .OrderByDescending(v => v.Date).ToList();

    public DiagramVersion? Get(string code, string version) => List(code).FirstOrDefault(v => v.Version == version);

    public DiagramVersion Add(DiagramDef d, string comment)
    {
        var now = DateTime.Now;
        var version = new DiagramVersion { Version = VersionFormat.Next(now, List(d.Code).Select(v => v.Version)), Date = now, Comment = comment, Diagram = d };
        documents.Put(Collections.DiagramVersions, d.Code + "/" + version.Version, JsonSerializer.Serialize(version, ModelStore.Json));
        return version;
    }

    public void Delete(string code, string version) => documents.Delete(Collections.DiagramVersions, code + "/" + version);

    public void DeleteAll(string code) { foreach (var d in Docs(code).ToList()) documents.Delete(Collections.DiagramVersions, d.Key); }

    public void Rename(string code, string newCode)
    {
        foreach (var d in Docs(code).ToList())
        {
            documents.Delete(Collections.DiagramVersions, d.Key);
            documents.Put(Collections.DiagramVersions, newCode + d.Key[d.Key.IndexOf('/')..], d.Content);
        }
    }
}
