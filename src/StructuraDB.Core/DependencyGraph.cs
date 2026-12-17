namespace StructuraDB.Core;

/// <summary>Sens suivi depuis la table : ce qu'elle référence, ce qui la référence, ou les deux.</summary>
public enum GraphDirection { Both, Up, Down }

/// <summary>Table du graphe. Level : 0 = table de départ, négatif = référencée, positif = la référence ; la valeur est la distance.</summary>
public record GraphNode(string Id, int Level, TableDef? Table);

/// <summary>Tables liées à une table par clé étrangère, de proche en proche, rangées par niveau.</summary>
public record DependencyGraph(IReadOnlyList<GraphNode> Nodes, int HiddenUp, int HiddenDown)
{
    public const int MaxDepth = 3;

    /// <param name="depth">Nombre de niveaux suivis de chaque côté (1 à MaxDepth).</param>
    /// <param name="cap">Nombre maximum de tables par niveau ; le reste est compté dans HiddenUp et HiddenDown.</param>
    public static DependencyGraph Build(ModelStore store, TableDef root, GraphDirection direction, int depth, int cap)
    {
        depth = Math.Clamp(depth, 1, MaxDepth);
        var nodes = new List<GraphNode> { new(root.Id, 0, root) };
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { root.Id };
        // niveau par niveau, des deux côtés à la fois : une table liée directement reste à côté de la table de départ
        var sides = new List<Side>();
        if (direction != GraphDirection.Down) sides.Add(new(-1, t => t.ForeignKeys.Select(f => f.ParentId)));
        if (direction != GraphDirection.Up) sides.Add(new(1, t => store.ReferencedBy(t.Id).Select(x => x.Child.Id)));
        foreach (var s in sides) s.Frontier.Add(root);

        for (var level = 1; level <= depth; level++)
            foreach (var s in sides)
            {
                var found = s.Frontier.SelectMany(s.Next).Distinct(StringComparer.OrdinalIgnoreCase)
                    .Where(id => !seen.Contains(id) && !s.Hidden.Contains(id)).Order(StringComparer.OrdinalIgnoreCase).ToList();
                s.Frontier.Clear();
                foreach (var id in found.Take(cap))
                {
                    var table = store.Table(id);
                    seen.Add(id);
                    nodes.Add(new(table?.Id ?? id, s.Sign * level, table));
                    if (table != null) s.Frontier.Add(table);
                }
                s.Hidden.UnionWith(found.Skip(cap));
            }

        int Hidden(int sign) => sides.Where(s => s.Sign == sign).Sum(s => s.Hidden.Count(id => !seen.Contains(id)));
        return new(nodes, Hidden(-1), Hidden(1));
    }

    private sealed record Side(int Sign, Func<TableDef, IEnumerable<string>> Next)
    {
        public List<TableDef> Frontier { get; } = new();
        public HashSet<string> Hidden { get; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
