using Schemathena.Core;

namespace Schemathena.Tests;

/// <summary>Base fictive : un connecteur n'a pas besoin du format Oracle.</summary>
internal sealed class FakeSession(params TableDef[] tables) : ICatalogSession
{
    public Dictionary<string, TableDef> Read(string schema, IgnoreList ignore, List<string> ignored) =>
        schema == "broken" ? throw new InvalidOperationException("broken")
        : tables.Where(t => t.Schema.Equals(schema, StringComparison.OrdinalIgnoreCase)).ToDictionary(t => t.Code);
    public void Dispose() { }
}
