using System.Text.Json.Serialization;

namespace Schemathena.Core;

/// <summary>Élément graphique : cadre, dessin, note, texte, légende, ou lien vers un diagramme ou une page web.</summary>
public class DiagramShape
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "rect";   // group | rect | ellipse | note | text | diagram | url | database | actor | legend
    public double X { get; set; }
    public double Y { get; set; }
    public double W { get; set; }
    public double H { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Text { get; set; }
    /// <summary>Où mène l'élément : code d'un diagramme (diagram) ou adresse http(s) (url).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Target { get; set; }
    /// <summary>Légende : couleur → signification.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Dictionary<string, string>? Labels { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Color { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public double Size { get; set; }   // taille du texte
}
