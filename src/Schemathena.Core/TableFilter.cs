using System.Text.RegularExpressions;

namespace Schemathena.Core;

/// <summary>Tables techniques exclues du modèle : tables temporaires ODI (C$_, E$_, I$_, J$_…), corbeille Oracle (BIN$), index texte (DR$)…</summary>
public static class TableFilter
{
    static readonly Regex Technical = new(@"^[A-Za-z]{1,4}\$", RegexOptions.Compiled);
    public static bool IsExcluded(string tableCode) => Technical.IsMatch(tableCode);
}
