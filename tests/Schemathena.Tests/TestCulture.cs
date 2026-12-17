using System.Globalization;
using System.Runtime.CompilerServices;

namespace Schemathena.Tests;

static class TestCulture
{
    // les textes attendus sont en français : on ne dépend pas de la langue du poste (la CI tourne en anglais)
    [ModuleInitializer]
    internal static void French() =>
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
}
