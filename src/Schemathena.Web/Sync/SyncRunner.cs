using System.Data.Common;
using System.Diagnostics;
using Schemathena.Core;

namespace Schemathena;

/// <summary>
/// Lecture d'une base par son connecteur : essai de connexion, aperçu et synchro. Commun à l'administration et à la planification.
/// Les échecs attendus (connexion, droits, saisie) sont des ArgumentException ou InvalidOperationException au message affichable.
/// </summary>
public class SyncRunner(IEnumerable<ICatalogConnector> connectors, SyncSources sources, ModelStore store)
{
    public IReadOnlyList<ICatalogConnector> Connectors { get; } = connectors.ToList();

    /// <exception cref="ArgumentException">Type de base inconnu.</exception>
    public ICatalogConnector Connector(string? id) => Connectors.FirstOrDefault(c => c.Id == id)
        ?? throw new ArgumentException(Texts.Tr("err.unknownConnector", id ?? "", string.Join(", ", Connectors.Select(c => c.Id))));

    /// <summary>Ouvre puis referme une connexion, sans rien lire. Le mot de passe enregistré ne part que vers la base et le compte enregistrés.</summary>
    public (string Server, long Ms) Test(ConnectionTest t)
    {
        var connector = Connector(t.Connector);
        if (string.IsNullOrWhiteSpace(t.Address)) throw new ArgumentException(Texts.Tr("err.testAddress"));
        string address = t.Address.Trim(), user = t.User?.Trim() ?? "", password = t.Password ?? "";
        if (t.Password == null && t.SourceId != null && sources.Get(t.SourceId) is { } s)
        {
            if (!s.Reaches(connector.Id, address, user)) throw new ArgumentException(Texts.Tr("err.testPassword"));
            password = sources.Password(s);
        }
        var watch = Stopwatch.StartNew();
        return Read(connector, new CatalogLogin(address, user, password), session => (session.ServerVersion, watch.ElapsedMilliseconds));
    }

    /// <summary>Compare une base enregistrée au modèle, et l'y applique si apply. password vide = celui enregistré.</summary>
    public List<SchemaReport> Run(SyncSource s, string? password, string? schemas, bool prune, bool apply)
    {
        var connector = Connector(s.Connector);
        var names = CatalogSync.ParseSchemas(schemas);
        if (string.IsNullOrWhiteSpace(s.Address) || names.Length == 0) throw new ArgumentException(Texts.Tr("err.syncFields"));
        var login = new CatalogLogin(s.Address, s.User, string.IsNullOrEmpty(password) ? sources.Password(s) : password);
        return Read(connector, login, session => CatalogSync.Run(store, session, names, dry: !apply, prune));
    }

    private static T Read<T>(ICatalogConnector connector, CatalogLogin login, Func<ICatalogSession, T> read)
    {
        try
        {
            using var session = connector.Open(login);
            return read(session);
        }
        catch (Exception e) when (e is DbException or InvalidOperationException or ArgumentException or IOException or TimeoutException)
        {
            throw new InvalidOperationException(Texts.Tr("err.syncFailed", connector.Name, e.Message), e);
        }
    }
}
