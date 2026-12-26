using Schemathena.Core;

namespace Schemathena.Oracle;

public sealed class OracleConnector : ICatalogConnector
{
    public string Id => "oracle";
    public string Name => "Oracle";
    public string AddressExample => "host:1521/service";
    public ICatalogSession Open(CatalogLogin login) => new RowSession(new OracleRows(login.User, login.Password, login.Address));
}
