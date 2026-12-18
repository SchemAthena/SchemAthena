using Schemathena.Core;
using Schemathena.Oracle;

namespace Schemathena.App;

/// <summary>Types de base proposés par le site et par la commande « sync » : en ajouter un = une entrée ici.</summary>
internal static class Connectors
{
    public static readonly ICatalogConnector[] All = [new OracleConnector()];
}
