using StructuraDB.Core;

namespace StructuraDB.Components;

/// <summary>Filtres des listes de gauche (tables, diagrammes), partagés avec la page affichée à droite.</summary>
public class BrowseState
{
    public string Schema { get; set; } = "";
    public string Filter { get; set; } = "";
    public string DiagramSchema { get; set; } = "";
    public string DiagramFilter { get; set; } = "";
    public HashSet<string> ClosedGroups { get; } = new();

    /// <summary>Un filtre a été modifié : la page et la liste se redessinent.</summary>
    public event Action? Changed;
    public void Notify() => Changed?.Invoke();

    public IEnumerable<TableDef> Tables(ModelStore store)
    {
        var f = Hl.Terms(Filter);
        return store.Tables.Where(t => (Schema == "" || t.Schema == Schema)
            && (f.Length == 0 || Hl.Match(t.Code + " " + t.Label + " " + t.Comment, f)));
    }

    public IEnumerable<DiagramDef> Diagrams(ModelStore store)
    {
        var f = Hl.Terms(DiagramFilter);
        return store.Diagrams.Where(d => (DiagramSchema == "" || d.CategoryName == DiagramSchema) && Hl.Match(d.Code + " " + d.Name, f));
    }
}
