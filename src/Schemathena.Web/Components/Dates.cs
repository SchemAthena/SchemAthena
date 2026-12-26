using System.Globalization;
using Schemathena.Core;

namespace Schemathena.Components;

/// <summary>Dates dans la forme de la langue de l'interface (jour/mois/année en français comme en anglais).</summary>
public static class Dates
{
    private static CultureInfo Culture => CultureInfo.GetCultureInfo(Texts.Language == "en" ? "en-GB" : "fr-FR");
    public static string Day(DateTime d) => d.ToString("d", Culture);
    public static string Full(DateTime d) => d.ToString("G", Culture);
}
