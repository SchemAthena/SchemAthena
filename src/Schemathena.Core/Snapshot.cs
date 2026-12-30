namespace Schemathena.Core;

/// <summary>État complet du modèle à un instant (sert de référence pour calculer le delta de la version suivante).</summary>
public class Snapshot
{
    public string Version { get; set; } = "";
    public DateTime Date { get; set; }
    public List<TableDef> Tables { get; set; } = new();
    public List<DiagramDef> Diagrams { get; set; } = new();

    /// <summary>Changements d'une version supprimée dont l'état d'avant est inconnu : déjà dans cet état, mais encore à versionner.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<ChangeItem>? Carried { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public List<TableDef> Ignored { get; } = new();

    public static Snapshot Of(ModelStore s) => new Snapshot
    {
        Tables = s.Tables.OrderBy(t => t.Id).ToList(),
        // positions inutiles pour comparer : on ne garde que les identifiants de tables
        Diagrams = s.Diagrams.OrderBy(d => d.Code).Select(d => new DiagramDef { Code = d.Code, Name = d.Name, Category = d.Category, Links = d.Links, Shapes = d.Shapes, Tables = d.Tables.Select(t => new DiagramTable { Id = t.Id }).ToList() }).ToList(),
    }.Without(s.Ignore);

    /// <summary>Met les tables ignorées à part : les retirer du modèle n'est pas une suppression.</summary>
    public Snapshot Without(IgnoreList ignore)
    {
        Ignored.AddRange(Tables.Where(t => ignore.Matches(t.Schema, t.Code)));
        Tables.RemoveAll(Ignored.Contains);
        foreach (var d in Diagrams) d.Tables.RemoveAll(t => t.Id.Split('.', 2) is [var schema, var code] && ignore.Matches(schema, code));
        return this;
    }

    public Dictionary<string, TableDef> TableMap() => Tables.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, DiagramDef> DiagramMap() => Diagrams.ToDictionary(d => d.Code, StringComparer.OrdinalIgnoreCase);
}
