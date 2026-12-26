using System.Text.Json.Serialization;

namespace Schemathena.Core;

/// <summary>Lien ajouté à la main (« lien virtuel »), ou réglage d'un lien de clé étrangère (Fk = true).</summary>
public class DiagramLink
{
    public string Id { get; set; } = "";
    public string From { get; set; } = "";   // table (SCHEMA.TABLE) ou forme
    public string To { get; set; } = "";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Fk { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Hidden { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Label { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Style { get; set; }   // solid | dashed | dotted
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Start { get; set; }   // none | arrow | open | dot | diamond | crow
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? End { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Route { get; set; }   // straight | ortho | curve
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Color { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<DiagramPoint>? Points { get; set; }
}
