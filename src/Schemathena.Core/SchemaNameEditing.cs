using System.Text.Json;

namespace Schemathena.Core;

/// <summary>Ajout, modification, retrait et ordre des correspondances de SchemaNames.</summary>
public static class SchemaNameEditing
{
    /// <summary>Ajoute une correspondance (previous absent) ou en remplace une, à la même place.</summary>
    /// <exception cref="ArgumentException">Saisie incomplète, compte déjà présent, ou ligne à remplacer disparue ; rien n'est écrit.</exception>
    public static void Save(ModelStore store, SchemaNameRule? previous, SchemaNameRule rule)
    {
        rule = new(rule.Account.Trim(), rule.Schema.Trim().ToUpperInvariant());
        if (rule.Account == "" || rule.Schema == "") throw new ArgumentException(Texts.Tr("err.emptySchemaName"));
        var rules = SchemaNames.Rules.ToList();
        var at = previous == null ? rules.Count : Remove(rules, previous);
        if (rules.Any(r => r.Account.Equals(rule.Account, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException(Texts.Tr("err.patternExists", rule.Account));
        rules.Insert(at, rule);
        Write(store, rules);
    }

    public static void Delete(ModelStore store, SchemaNameRule rule)
    {
        var rules = SchemaNames.Rules.ToList();
        Remove(rules, rule);
        Write(store, rules);
    }

    /// <summary>Remonte une ligne d'un rang : entre deux motifs, le premier l'emporte.</summary>
    public static void MoveUp(ModelStore store, SchemaNameRule rule)
    {
        var rules = SchemaNames.Rules.ToList();
        var at = Remove(rules, rule);
        rules.Insert(Math.Max(0, at - 1), rule);
        Write(store, rules);
    }

    private static int Remove(List<SchemaNameRule> rules, SchemaNameRule rule)
    {
        var at = rules.IndexOf(rule);
        if (at < 0) throw new ArgumentException(Texts.Tr("err.patternGone", rule.Account));
        rules.RemoveAt(at);
        return at;
    }

    private static void Write(ModelStore store, List<SchemaNameRule> rules) =>
        ModelSettings.Save(store, SchemaNames.Setting, rules.Count == 0 ? null : JsonSerializer.Serialize(rules.ToDictionary(r => r.Account, r => r.Schema), ModelStore.Json));
}
