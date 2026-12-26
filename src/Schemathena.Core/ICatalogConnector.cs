namespace Schemathena.Core;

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
