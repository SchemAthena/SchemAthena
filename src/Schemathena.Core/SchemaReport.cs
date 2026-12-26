namespace Schemathena.Core;

public class SchemaReport
{
    public string Source = "", Owner = "";   // nom demandé, schéma du modèle
    public bool Unreadable;           // aucune table visible : schéma laissé tel quel
    public int InModel, InDb;
    public List<string> Added = new(), Removed = new(), Excluded = new(), Ignored = new();   // Ignored : en base ou dans le modèle, listées dans la liste d’exclusion
    public int IgnoredRemoved;        // dont retirées du modèle par cette synchro
    public Dictionary<string, List<string>> Changed = new(StringComparer.OrdinalIgnoreCase);
    public int OtherUpdates;          // commentaires repris de la base, ordre des colonnes…
    public bool Pruned;               // tables absentes supprimées (ou à supprimer, en simulation)
}
