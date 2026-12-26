namespace Schemathena.Core;

/// <summary>Écarts entre deux états du modèle.</summary>
public class ModelChanges
{
    public List<TableDef> Added = new(), Removed = new();
    public List<TableDef> Ignored = new();   // présentes à la version précédente, ignorées depuis : pas une suppression
    public List<TableChange> Modified = new();
    public List<DiagramDef> DiagramsAdded = new(), DiagramsRemoved = new();
    public List<TableChange> DiagramsModified = new();
    public int Total => Ignored.Count + Added.Count + Removed.Count + Modified.Count + DiagramsAdded.Count + DiagramsRemoved.Count + DiagramsModified.Count;
}
