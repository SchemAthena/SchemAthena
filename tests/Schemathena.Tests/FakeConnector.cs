using Schemathena.Core;

namespace Schemathena.Tests;

/// <summary>Connecteur fictif : retient les accès demandés.</summary>
internal sealed class FakeConnector(params TableDef[] tables) : ICatalogConnector
{
    public List<CatalogLogin> Logins { get; } = [];
    public string Id => "fake";
    public string Name => "Fake";
    public string AddressExample => "host";
    public ICatalogSession Open(CatalogLogin login) { Logins.Add(login); return new FakeSession(tables); }
}
