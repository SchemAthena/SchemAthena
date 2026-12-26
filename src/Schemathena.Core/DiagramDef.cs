using System.Text.Json.Serialization;

namespace Schemathena.Core;

public class DiagramDef
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Category { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Description { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public DiagramViewOptions? View { get; set; }
    public List<DiagramTable> Tables { get; set; } = new();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<DiagramLink>? Links { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<DiagramShape>? Shapes { get; set; }

    /// <summary>Éléments « lien vers un diagramme » dont la cible est choisie.</summary>
    [JsonIgnore]
    public IEnumerable<DiagramShape> DiagramLinks => (Shapes ?? []).Where(s => s.Type == "diagram" && !string.IsNullOrEmpty(s.Target));

    /// <summary>Schéma choisi pour le diagramme, sinon le schéma majoritaire de ses tables.</summary>
    [JsonIgnore]
    public string CategoryName => !string.IsNullOrWhiteSpace(Category) ? Category
        : Tables.GroupBy(t => t.Id.Split('.')[0]).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key ?? Texts.Tr("common.others");
}
