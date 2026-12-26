using System.IO.Enumeration;
using System.Text.Json;

namespace Schemathena.Core;

/// <summary>
/// Conventions de nommage (document « conventions »). Motifs : « * » = suite quelconque, « ? » = un caractère,
/// « {TABLE} » = nom de la table, par exemple « {TABLE}_CREATED_AT ».
/// </summary>
public class Conventions
{
    public const string Setting = "conventions";

    /// <summary>Colonnes techniques, masquées par défaut dans la fiche d'une table.</summary>
    public List<string> SystemColumns { get; set; } = new() { "CREATED_AT", "CREATED_BY", "UPDATED_AT", "UPDATED_BY", "DELETED_AT" };
    /// <summary>Une table qui contient une de ces colonnes est une table de référence. Vide = aucune.</summary>
    public List<string> ReferenceColumns { get; set; } = new();

    public static Conventions Current { get; private set; } = new();

    public static void Load(IDocumentStore documents) =>
        Current = documents.Get(Collections.Settings, Setting) is { } json ? Parse(json) : new();

    /// <exception cref="JsonException">Le texte n'a pas la forme attendue.</exception>
    public static Conventions Parse(string json)
    {
        var c = JsonSerializer.Deserialize<Conventions>(json, ModelStore.Json) ?? new();
        if (c.SystemColumns is null || c.ReferenceColumns is null || c.SystemColumns.Concat(c.ReferenceColumns).Any(string.IsNullOrWhiteSpace))
            throw new JsonException(Texts.Tr("err.emptyPattern"));
        return c;
    }

    internal static bool Matches(List<string> patterns, TableDef t, ColumnDef c)
    {
        foreach (var p in patterns)
            if (FileSystemName.MatchesSimpleExpression(p.Replace("{TABLE}", t.Code, StringComparison.OrdinalIgnoreCase), c.Code)) return true;
        return false;
    }
}
