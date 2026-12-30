namespace Schemathena.Core;

/// <summary>Ce qu'il faut pour revenir de l'état d'une version à celui de la précédente : enregistré avec la version, utilisé si on la supprime.</summary>
public class VersionUndo
{
    public List<string> AddedTables { get; set; } = new();      // SCHEMA.TABLE, absentes de la version précédente
    public List<string> AddedDiagrams { get; set; } = new();
    public List<TableDef> Tables { get; set; } = new();         // telles qu'elles étaient avant d'être modifiées, supprimées ou ignorées
    public List<DiagramDef> Diagrams { get; set; } = new();
    public List<ChangeItem>? Carried { get; set; }              // changements en attente repris par la version

    public static VersionUndo Of(Snapshot before, ModelChanges c)
    {
        var tables = before.TableMap(); var diagrams = before.DiagramMap();
        return new()
        {
            AddedTables = c.Added.Select(t => t.Id).ToList(),
            AddedDiagrams = c.DiagramsAdded.Select(d => d.Code).ToList(),
            Tables = c.Modified.Select(m => tables[m.Id]).Concat(c.Removed).Concat(c.Ignored).ToList(),
            Diagrams = c.DiagramsModified.Select(m => diagrams[m.Id]).Concat(c.DiagramsRemoved).ToList(),
            Carried = before.Carried,
        };
    }

    /// <summary>Ramène la référence à l'état de la version précédente.</summary>
    public void Apply(Snapshot state)
    {
        var tables = AddedTables.Concat(Tables.Select(t => t.Id)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var diagrams = AddedDiagrams.Concat(Diagrams.Select(d => d.Code)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        state.Tables.RemoveAll(t => tables.Contains(t.Id)); state.Tables.AddRange(Tables);
        state.Diagrams.RemoveAll(d => diagrams.Contains(d.Code)); state.Diagrams.AddRange(Diagrams);
        state.Carried = Carried;
    }
}
