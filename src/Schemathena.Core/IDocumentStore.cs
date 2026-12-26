namespace Schemathena.Core;

/// <summary>
/// Stockage de SchemAthena : des documents texte rangés par collection et par clé.
/// Une base de données (SQLite aujourd'hui) ou un dossier de fichiers l'implémentent ; une autre base n'a que ces cinq méthodes à fournir.
/// </summary>
public interface IDocumentStore
{
    /// <summary>Documents d'une collection dont la clé commence par le préfixe (casse indifférente).</summary>
    IEnumerable<Document> All(string collection, string prefix = "");
    string? Get(string collection, string key);
    void Put(string collection, string key, string content);
    void Delete(string collection, string key);
    /// <summary>Exécute les écritures en une seule transaction quand le stockage le permet.</summary>
    void Batch(Action action);
}
