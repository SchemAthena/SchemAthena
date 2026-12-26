namespace Schemathena.Core;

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
