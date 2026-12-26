using System.Text.Json;

namespace Schemathena.Core;

/// <summary>Ajout, modification et retrait des motifs de Conventions. La première écriture fige aussi les valeurs par défaut affichées.</summary>
public static class ConventionEditing
{
    public static List<ConventionRule> All() =>
    [
        .. Conventions.Current.SystemColumns.Select(p => new ConventionRule(ConventionKind.System, p)),
        .. Conventions.Current.ReferenceColumns.Select(p => new ConventionRule(ConventionKind.Reference, p)),
    ];

    /// <summary>Aucun réglage enregistré : les valeurs par défaut s'appliquent.</summary>
    public static bool IsDefault(ModelStore store) => ModelSettings.Read(store, Conventions.Setting) == "";

    public static void Reset(ModelStore store) => ModelSettings.Save(store, Conventions.Setting, null);

    /// <summary>Ajoute un motif (previous absent) ou en remplace un.</summary>
    /// <exception cref="ArgumentException">Motif vide, déjà présent, ou motif à remplacer disparu ; rien n'est écrit.</exception>
    public static void Save(ModelStore store, ConventionRule? previous, ConventionRule rule)
    {
        rule = rule with { Pattern = rule.Pattern.Trim() };
        if (rule.Pattern == "") throw new ArgumentException(Texts.Tr("err.patternRequired"));
        var rules = All();
        var at = previous == null ? rules.Count : Remove(rules, previous);
        if (rules.Any(r => r.Kind == rule.Kind && r.Pattern.Equals(rule.Pattern, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException(Texts.Tr("err.patternExists", rule.Pattern));
        rules.Insert(at, rule);
        Write(store, rules);
    }

    /// <exception cref="ArgumentException">Le motif n'existe plus.</exception>
    public static void Delete(ModelStore store, ConventionRule rule)
    {
        var rules = All();
        Remove(rules, rule);
        Write(store, rules);
    }

    private static int Remove(List<ConventionRule> rules, ConventionRule rule)
    {
        var at = rules.IndexOf(rule);
        if (at < 0) throw new ArgumentException(Texts.Tr("err.patternGone", rule.Pattern));
        rules.RemoveAll(r => r == rule);
        return at;
    }

    private static void Write(ModelStore store, List<ConventionRule> rules)
    {
        List<string> Of(ConventionKind kind) => rules.Where(r => r.Kind == kind).Select(r => r.Pattern).ToList();
        var conventions = new Conventions { SystemColumns = Of(ConventionKind.System), ReferenceColumns = Of(ConventionKind.Reference) };
        ModelSettings.Save(store, Conventions.Setting, JsonSerializer.Serialize(conventions, ModelStore.Json));
    }
}
