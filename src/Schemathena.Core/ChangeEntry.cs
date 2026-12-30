using System.Text.Json.Serialization;

namespace Schemathena.Core;

/// <summary>Une version du modèle : numéro AA.SS.N (année, semaine ISO, n° dans la semaine) ou nom libre (ex. Init), commentaire, et ce qui a changé depuis la version précédente.</summary>
public class ChangeEntry
{
    public string Version { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Now;
    public string Comment { get; set; } = "";
    public bool Initial { get; set; }                  // première version : état de départ, pas de détail
    public int Tables { get; set; }                    // taille du modèle à cette version
    public int Diagrams { get; set; }
    public List<ChangeItem> Items { get; set; } = new();

    /// <summary>Retour à la version précédente ; absent des versions créées avant la 4.2.0.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public VersionUndo? Undo { get; set; }

    /// <summary>Changements pas encore versionnés (jamais enregistrés) : ni numéro ni date.</summary>
    [JsonIgnore]
    public bool Pending { get; set; }
}
