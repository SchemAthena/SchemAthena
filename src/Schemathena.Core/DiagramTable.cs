using System.Text.Json.Serialization;

namespace Schemathena.Core;

public class DiagramTable
{
    public string Id { get; set; } = "";   // SCHEMA.TABLE
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    /// <summary>Table masquée dans ce diagramme (position conservée).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Hidden { get; set; }
    /// <summary>Colonnes repliées : seul l'en-tête de la table est affiché.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Collapsed { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Color { get; set; }
}
