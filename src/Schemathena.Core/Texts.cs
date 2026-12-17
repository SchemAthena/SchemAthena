using System.Globalization;
using System.Text.Json;

namespace Schemathena.Core;

/// <summary>
/// Textes de l'interface, traduits dans les fichiers JSON embarqués « Resources/i18n/{langue}.json ».
/// La langue suit la culture d'interface du fil courant (CultureInfo.CurrentUICulture), réglée par le site
/// (cookie ou configuration) ou par la ligne de commande ; une langue non traduite retombe sur DefaultLanguage.
/// </summary>
public static class Texts
{
    /// <summary>Langues disponibles : une par fichier JSON.</summary>
    public static readonly string[] Languages = { "fr", "en" };

    /// <summary>Langue quand la culture courante n'est pas traduite (réglage Schemathena:Language).</summary>
    public static string DefaultLanguage { get; set; } = "fr";

    static readonly Dictionary<string, IReadOnlyDictionary<string, string>> All = Languages.ToDictionary(l => l, Load);

    static IReadOnlyDictionary<string, string> Load(string language)
    {
        using var s = typeof(Texts).Assembly.GetManifestResourceStream($"Schemathena.i18n.{language}.json")
            ?? throw new InvalidOperationException($"Missing resource i18n/{language}.json");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(s) ?? new();
    }

    /// <summary>Code de langue reconnu (« fr », « en »), ou null.</summary>
    public static string? Normalize(string? language)
    {
        var l = (language ?? "").Trim().ToLowerInvariant();
        if (l.Length > 2) l = l[..2];
        return Languages.Contains(l) ? l : null;
    }

    /// <summary>Langue en cours.</summary>
    public static string Language => Normalize(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) ?? Normalize(DefaultLanguage) ?? "fr";

    /// <summary>Change la langue du fil courant (et de ce qu'il lance).</summary>
    public static void Use(string? language) =>
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(Normalize(language) ?? Normalize(DefaultLanguage) ?? "fr");

    /// <summary>Tous les textes d'une langue (pour les pages et scripts du navigateur).</summary>
    public static IReadOnlyDictionary<string, string> For(string language) => All[Normalize(language) ?? "fr"];

    /// <summary>Texte traduit ; args remplacent {0}, {1}… Clé inconnue : le français, sinon la clé elle-même.</summary>
    public static string Tr(string key, params object?[] args)
    {
        var text = All[Language].TryGetValue(key, out var t) ? t : All["fr"].TryGetValue(key, out var f) ? f : key;
        return args.Length == 0 ? text : string.Format(CultureInfo.CurrentCulture, text, args);
    }

    static readonly System.Text.RegularExpressions.Regex Token = new(@"\{\{([\w.]+)\}\}");

    /// <summary>Traduit les jetons {{clé}} d'un texte enregistré (lignes d'écart de l'historique) dans la langue courante.</summary>
    public static string Expand(string text) => text.Contains("{{") ? Token.Replace(text, m => Tr(m.Groups[1].Value)) : text;

    /// <summary>Choix entre singulier et pluriel : clé « .one » si n vaut 0 ou 1 en français, 1 en anglais ; « .other » sinon.</summary>
    public static string Plural(string key, int n, params object?[] args)
    {
        var one = n == 1 || (n == 0 && Language == "fr");
        return Tr(key + (one ? ".one" : ".other"), new object?[] { n }.Concat(args).ToArray());
    }
}
