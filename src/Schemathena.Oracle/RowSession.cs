using Schemathena.Core;

namespace Schemathena.Oracle;

/// <summary>Catalogue au format Oracle, lu en direct ou depuis des CSV.</summary>
public sealed class RowSession(IRowSource source) : ICatalogSession
{
    public string ServerVersion => (source as OracleRows)?.ServerVersion ?? "";

    // noms de comptes en majuscules, comme dans le catalogue
    public Dictionary<string, TableDef> Read(string schema, IgnoreList ignore, List<string> ignored) =>
        CatalogReader.Read(source, schema.ToUpperInvariant(), ignore, ignored);

    public void Dispose() => source.Dispose();
}
