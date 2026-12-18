namespace Schemathena.Core;

/// <summary>Accès à une base, le temps d'une synchro : jamais enregistré ni journalisé.</summary>
public sealed class CatalogLogin(string address, string user, string password)
{
    public string Address { get; } = address;
    public string User { get; } = user;
    public string Password { get; } = password;
}

/// <summary>
/// Type de base dont on sait lire la structure. Pour en ajouter un : implémenter cette interface et l'enregistrer
/// avec services.AddSingleton&lt;ICatalogConnector, MonConnecteur&gt;() ; l'administration le propose alors d'elle-même.
/// L'exécutable a sa liste dans Schemathena.App/Connectors.cs, commune au site et à la ligne de commande.
/// </summary>
public interface ICatalogConnector
{
    /// <summary>Identifiant stable, par exemple « oracle ».</summary>
    string Id { get; }
    /// <summary>Nom affiché (nom de produit, non traduit).</summary>
    string Name { get; }
    /// <summary>Forme de l'adresse attendue, affichée dans le champ, par exemple « host:1521/service ».</summary>
    string AddressExample { get; }
    /// <summary>Ouvre une connexion, utilisée en lecture seule.</summary>
    ICatalogSession Open(CatalogLogin login);
}

/// <summary>Connexion ouverte sur le catalogue d'une base.</summary>
public interface ICatalogSession : IDisposable
{
    /// <summary>Version du serveur, pour information ; vide si inconnue.</summary>
    string ServerVersion => "";
    /// <summary>
    /// Tables d'un schéma, par code. Leur schéma est SchemaNames.Normalize(schema) ; celles que la liste d'exclusion
    /// écarte sont ajoutées à ignored. Vide = rien de visible.
    /// </summary>
    Dictionary<string, TableDef> Read(string schema, IgnoreList ignore, List<string> ignored);
}

/// <summary>Synchro du modèle avec une base, commune à la ligne de commande et à l'administration.</summary>
public static class CatalogSync
{
    public static string[] ParseSchemas(string? schemas) =>
        (schemas ?? "").Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>Lit tous les schémas, puis les fusionne : tout est écrit, ou rien. Un schéma sans table visible est laissé tel quel.</summary>
    public static List<SchemaReport> Run(ModelStore store, ICatalogSession session, IEnumerable<string> schemas, bool dry, bool prune)
    {
        var ignore = store.Ignore;
        var read = schemas.Select(name =>
        {
            var ignored = new List<string>();
            return (name, tables: session.Read(name, ignore, ignored), ignored);
        }).ToList();

        var reports = new List<SchemaReport>();
        store.Batch(() =>
        {
            // copie de travail : en cas d'échec, le modèle en mémoire reste celui de la base
            var work = new ModelStore(store.Documents);
            foreach (var (name, tables, ignored) in read)
            {
                // Garde-fou : une lecture vide (droits insuffisants) ne doit jamais vider le modèle.
                var report = tables.Count == 0
                    ? new SchemaReport { Owner = SchemaNames.Normalize(name), Unreadable = true }
                    : Merger.Apply(work, name, tables, ignore, ignored, dry, prune);
                report.Source = name;
                reports.Add(report);
            }
        });
        if (!dry) store.Load();
        return reports;
    }
}
