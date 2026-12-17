using System.IO.Enumeration;
using System.Text.Json;

namespace StructuraDB.Core;

/// <summary>
/// Correspondance facultative entre les noms de comptes lus en base et les noms de schéma du modèle
/// (document « schema-names ») : { "APP_TEST": "APP", "APP_DEV?": "APP" }.
/// « * » = suite quelconque, « ? » = un caractère ; un nom exact passe avant les motifs, puis le premier motif l'emporte.
/// Sans réglage, les noms sont seulement mis en majuscules.
/// </summary>
public static class SchemaNames
{
    public const string Setting = "schema-names";

    private static IReadOnlyList<(string Pattern, string Schema)> _rules = Array.Empty<(string, string)>();

    public static void Load(IDocumentStore documents) =>
        _rules = documents.Get(Collections.Settings, Setting) is { } json ? Parse(json) : Array.Empty<(string, string)>();

    /// <exception cref="JsonException">Le texte n'est pas un objet JSON { "compte": "schéma" }.</exception>
    public static IReadOnlyList<(string Pattern, string Schema)> Parse(string json)
    {
        var map = JsonSerializer.Deserialize<Dictionary<string, string?>>(json) ?? new();
        if (map.Any(x => string.IsNullOrWhiteSpace(x.Key) || string.IsNullOrWhiteSpace(x.Value)))
            throw new JsonException("Un nom de compte ou de schéma est vide.");
        return map.Select(x => (x.Key.Trim(), x.Value!.Trim().ToUpperInvariant())).ToList();
    }

    public static string Normalize(string name)
    {
        name = name.Trim();
        var rules = _rules;
        foreach (var (pattern, schema) in rules)
            if (pattern.Equals(name, StringComparison.OrdinalIgnoreCase)) return schema;
        foreach (var (pattern, schema) in rules)
            if (FileSystemName.MatchesSimpleExpression(pattern, name)) return schema;
        return name.ToUpperInvariant();
    }
}
