using System.Text.Json.Serialization;

namespace Schemathena.Core;

/// <summary>Élément graphique : groupe, rectangle, ellipse, note ou texte.</summary>
public class DiagramShape
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "rect";   // group | rect | ellipse | note | text
    public double X { get; set; }
    public double Y { get; set; }
    public double W { get; set; }
    public double H { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Text { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Color { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public double Size { get; set; }   // taille du texte
}
