namespace Schemathena.Core;

/// <summary>Réglages d'affichage enregistrés avec le diagramme : le site l'ouvre comme dans l'éditeur.</summary>
public class DiagramViewOptions
{
    public bool Keys { get; set; } = true;
    public bool Data { get; set; } = true;
    public bool Labels { get; set; }
    public bool Types { get; set; } = true;   // type des colonnes et « NN »
    public int Max { get; set; } = 20;    // lignes par table, 0 = toutes
    public int Text { get; set; } = 100;  // %
}
