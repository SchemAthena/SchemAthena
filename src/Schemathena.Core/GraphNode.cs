namespace Schemathena.Core;

/// <summary>Table du graphe. Level : 0 = table de départ, négatif = référencée, positif = la référence ; la valeur est la distance.</summary>
public record GraphNode(string Id, int Level, TableDef? Table);
