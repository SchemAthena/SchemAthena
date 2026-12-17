using Schemathena.Core;

namespace Schemathena.Tests;

public class DependencyGraphTests
{
    private static Dictionary<string, int> Levels(DependencyGraph g) => g.Nodes.ToDictionary(n => n.Id, n => n.Level);

    private static TableDef Child(string code, params string[] parents)
    {
        var t = Samples.Table("S", code, "ID");
        t.ForeignKeys = parents.Select(p => new ForeignKeyDef { Name = "FK_" + code + "_" + p, ParentSchema = "S", ParentTable = p }).ToList();
        return t;
    }

    [Fact]
    public void First_level_holds_direct_relations_on_each_side()
    {
        var store = Samples.Demo();
        var g = DependencyGraph.Build(store, store.Table("VENTES.PRODUIT")!, GraphDirection.Both, 1, 15);
        Assert.Equal(new Dictionary<string, int> { ["VENTES.PRODUIT"] = 0, ["VENTES.CATEGORIE"] = -1, ["STOCK.NIVEAU_STOCK"] = 1, ["VENTES.LIGNE_COMMANDE"] = 1 }, Levels(g));
    }

    [Fact]
    public void Depth_follows_relations_in_the_chosen_direction_only()
    {
        var store = Samples.Demo();
        var up = DependencyGraph.Build(store, store.Table("VENTES.LIGNE_COMMANDE")!, GraphDirection.Up, 3, 15);
        Assert.Equal(new Dictionary<string, int> { ["VENTES.LIGNE_COMMANDE"] = 0, ["VENTES.COMMANDE"] = -1, ["VENTES.PRODUIT"] = -1, ["VENTES.CLIENT"] = -2, ["VENTES.CATEGORIE"] = -2 }, Levels(up));
        var down = DependencyGraph.Build(store, store.Table("VENTES.CATEGORIE")!, GraphDirection.Down, 3, 15);
        Assert.Equal(2,Levels(down)["VENTES.LIGNE_COMMANDE"]);
    }

    [Fact]
    public void Cycles_and_self_references_show_each_table_once()
    {
        var store = Samples.Empty();
        foreach (var t in new[] { Child("A", "A", "B"), Child("B", "C"), Child("C", "A") }) store.SaveTable(t);
        var g = DependencyGraph.Build(store, store.Table("S.A")!, GraphDirection.Both, 3, 15);
        Assert.Equal(new Dictionary<string, int> { ["S.A"] = 0, ["S.B"] = -1, ["S.C"] = 1 }, Levels(g));
    }

    [Fact]
    public void Cap_counts_what_is_left_out_and_unknown_tables_are_kept()
    {
        var store = Samples.Empty();
        store.SaveTable(Child("A", "INCONNUE"));
        foreach (var c in new[] { "D", "B", "C" }) store.SaveTable(Child(c, "A"));
        var g = DependencyGraph.Build(store, store.Table("S.A")!, GraphDirection.Both, 1, 2);
        Assert.Equal(new[] { "S.A", "S.INCONNUE", "S.B", "S.C" }, g.Nodes.Select(n => n.Id));
        Assert.Null(g.Nodes[1].Table);
        Assert.Equal((0, 1), (g.HiddenUp, g.HiddenDown));
    }
}
