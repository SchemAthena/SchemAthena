using System.Text.RegularExpressions;

namespace Schemathena.Core;

/// <summary>
/// Tables que la synchro ignore (reprises, interventions, sauvegardes, temporaires…) : jamais lues, et retirées du modèle si elles y sont.
/// Un document par schéma, un motif par ligne (« * » = suite quelconque, « ? » = un caractère, casse indifférente) ;
/// les lignes commençant par # sont des commentaires.
/// </summary>
public class IgnoreList
{
    private readonly Dictionary<string, Regex> _bySchema = new(StringComparer.OrdinalIgnoreCase);

    public static IgnoreList Load(IDocumentStore documents)
    {
        var list = new IgnoreList();
        foreach (var doc in documents.All(Collections.Ignore))
        {
            var patterns = doc.Content.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#'))
                .Select(p => Regex.Escape(p).Replace("\\*", ".*").Replace("\\?", ".")).ToList();
            if (patterns.Count > 0)
                list._bySchema[doc.Key] = new Regex("^(?:" + string.Join("|", patterns) + ")$", RegexOptions.IgnoreCase);
        }
        return list;
    }

    /// <summary>Liste d'un schéma telle qu'elle a été saisie ; vide s'il n'en a pas.</summary>
    public static string Read(IDocumentStore documents, string schema) => documents.Get(Collections.Ignore, schema) ?? "";

    /// <summary>Enregistre la liste d'un schéma ; un texte vide la supprime.</summary>
    public static void Save(IDocumentStore documents, string schema, string? patterns)
    {
        var key = DocumentPaths.Safe(schema.Trim().ToUpperInvariant());
        if (string.IsNullOrWhiteSpace(patterns)) documents.Delete(Collections.Ignore, key);
        else documents.Put(Collections.Ignore, key, patterns);
    }

    /// <summary>schema = nom normalisé (voir SchemaNames), comme dans le modèle.</summary>
    public bool Matches(string schema, string tableCode) => _bySchema.TryGetValue(schema, out var r) && r.IsMatch(tableCode);
}
