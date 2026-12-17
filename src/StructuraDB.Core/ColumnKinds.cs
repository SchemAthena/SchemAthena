using System.IO.Enumeration;
using System.Text.Json;

namespace StructuraDB.Core;

public enum ColKind { Key, Data, System }

/// <summary>
/// Conventions de nommage (document « conventions »). Motifs : « * » = suite quelconque, « ? » = un caractère,
/// « {TABLE} » = code de la table, par exemple « {TABLE}_CREATED_AT ».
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
            throw new JsonException("Un motif de colonne est vide.");
        return c;
    }

    internal static bool Matches(List<string> patterns, TableDef t, ColumnDef c)
    {
        foreach (var p in patterns)
            if (FileSystemName.MatchesSimpleExpression(p.Replace("{TABLE}", t.Code, StringComparison.OrdinalIgnoreCase), c.Code)) return true;
        return false;
    }
}

/// <summary>Classement des colonnes (clés / données / système) et notion de « table de référence ».</summary>
public static class ColumnKinds
{
    public static bool IsSystem(this TableDef t, ColumnDef c) => Conventions.Matches(Conventions.Current.SystemColumns, t, c);

    public static bool IsKey(this TableDef t, ColumnDef c) =>
        t.Pk.Contains(c.Code) || t.ForeignKeys.Any(f => f.Columns.Any(x => x.Child == c.Code));

    public static ColKind Kind(this TableDef t, ColumnDef c) =>
        t.IsKey(c) ? ColKind.Key : t.IsSystem(c) ? ColKind.System : ColKind.Data;

    public static bool IsReference(this TableDef t) => t.Columns.Any(c => Conventions.Matches(Conventions.Current.ReferenceColumns, t, c));

    public static List<ColumnDef> Visible(this TableDef t, bool keys, bool data, bool system) =>
        t.Columns.Where(c => t.Kind(c) switch { ColKind.Key => keys, ColKind.Data => data, _ => system }).ToList();
}
