using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Schemathena.Core;

/// <summary>
/// Forme des numéros de version proposés automatiquement (modèle et diagrammes), réglage « version-format ».
/// Jetons : {yyyy} {yy} année, {MM} mois, {dd} jour, {ww} semaine ISO, {n} compteur ({nn}, {nnn} : sur 2 ou 3 chiffres).
/// Le compteur repart à 1 dès que le reste du numéro change (nouvelle semaine pour « {yy}.{ww}.{n} ») ; sans date, il ne repart jamais (« 1.{n} »).
/// Avec {ww}, l'année est celle de la semaine ISO (le 31 décembre peut tomber en semaine 1 de l'année suivante).
/// </summary>
public partial class VersionFormat
{
    public const string Setting = "version-format";
    public const string Default = "{yy}.{ww}.{n}";
    /// <summary>Formes proposées par l'administration ; toute autre forme valide est admise.</summary>
    public static readonly string[] Presets = { Default, "{yyyy}.{MM}.{n}", "{yyyy}{MM}{dd}.{n}", "v{n}", "1.{n}" };

    public string Format { get; set; } = Default;

    public static VersionFormat Current { get; private set; } = new();

    public static void Load(IDocumentStore documents) =>
        Current = documents.Get(Collections.Settings, Setting) is { } json ? Parse(json) : new();

    [GeneratedRegex(@"\{(yyyy|yy|MM|dd|ww|n{1,3})\}")]
    private static partial Regex Token();

    /// <exception cref="JsonException">Forme absente, sans compteur, ou qui ne donnerait pas un numéro admis.</exception>
    public static VersionFormat Parse(string json)
    {
        var f = JsonSerializer.Deserialize<VersionFormat>(json, ModelStore.Json) ?? new();
        Check(f.Format);
        return f;
    }

    /// <exception cref="JsonException"></exception>
    public static void Check(string? format)
    {
        if (string.IsNullOrWhiteSpace(format)) throw new JsonException(Texts.Tr("err.versionFormatEmpty"));
        if (Token().Matches(format).Count(m => m.Groups[1].Value[0] == 'n') != 1) throw new JsonException(Texts.Tr("err.versionFormatCounter", format));
        if (!ChangeLog.IsVersionName(Render(format, new DateTime(2026, 12, 21), 1))) throw new JsonException(Texts.Tr("err.versionFormatChars", format));
    }

    private static string Value(string token, DateTime d, bool iso, int n) => token switch
    {
        "yyyy" => (iso ? ISOWeek.GetYear(d) : d.Year).ToString("0000", CultureInfo.InvariantCulture),
        "yy" => ((iso ? ISOWeek.GetYear(d) : d.Year) % 100).ToString("00", CultureInfo.InvariantCulture),
        "MM" => d.Month.ToString("00", CultureInfo.InvariantCulture),
        "dd" => d.Day.ToString("00", CultureInfo.InvariantCulture),
        "ww" => ISOWeek.GetWeekOfYear(d).ToString(CultureInfo.InvariantCulture),
        _ => n.ToString(new string('0', token.Length), CultureInfo.InvariantCulture),   // n, nn, nnn
    };

    public static string Render(string format, DateTime date, int n)
    {
        var iso = format.Contains("{ww}");
        return Token().Replace(format, m => Value(m.Groups[1].Value, date, iso, n));
    }

    /// <summary>Prochain numéro : forme rendue pour la date, compteur = plus grand compteur des numéros de même forme + 1.</summary>
    public static string Next(string format, DateTime date, IEnumerable<string> existing)
    {
        // tout est fixé sauf le compteur : « 26\.51\.(\d+) »
        var iso = format.Contains("{ww}");
        var pattern = new StringBuilder("^");
        var last = 0;
        foreach (Match m in Token().Matches(format))
        {
            var t = m.Groups[1].Value;
            pattern.Append(Regex.Escape(format[last..m.Index])).Append(t[0] == 'n' ? @"(\d+)" : Regex.Escape(Value(t, date, iso, 0)));
            last = m.Index + m.Length;
        }
        var re = new Regex(pattern.Append(Regex.Escape(format[last..])).Append('$').ToString(), RegexOptions.IgnoreCase);
        var max = 0;
        foreach (var v in existing)
            if (re.Match(v) is { Success: true } x && int.TryParse(x.Groups[1].Value, out var i)) max = Math.Max(max, i);
        return Render(format, date, max + 1);
    }

    public static string Next(DateTime date, IEnumerable<string> existing) => Next(Current.Format, date, existing);
}
