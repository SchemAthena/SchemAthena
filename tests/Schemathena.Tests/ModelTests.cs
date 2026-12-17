using Schemathena.Core;

namespace Schemathena.Tests;

public class ModelTests
{
    [Fact]
    public void Structure_diff_lists_added_removed_and_changed_columns()
    {
        var before = Samples.Table("S", "T", "A", "B");
        var after = Samples.Table("S", "T", "A", "C");
        after.Columns[0].Type = "DATE";
        var lines = ModelDiff.Structure(before, after);   // enregistrées sans langue, traduites à l'affichage
        Assert.Equal(new[] { "+ {{diff.column}} C NUMBER", "- {{diff.column}} B", "~ {{diff.column}} A : type NUMBER → DATE" }, lines);
        Assert.Equal(new[] { "+ colonne C NUMBER", "- colonne B", "~ colonne A : type NUMBER → DATE" }, lines.Select(Texts.Expand));
    }

    [Fact]
    public void Identical_tables_have_no_diff() =>
        Assert.Empty(ModelDiff.Table(Samples.Table("S", "T", "A"), Samples.Table("S", "T", "A")));

    [Fact]
    public void Version_records_changes_since_the_previous_one()
    {
        var store = Samples.Demo();
        Versioning.Commit(store, Versioning.Preview(store, "v1", null));
        Assert.True(Versioning.IsEmpty(Versioning.Preview(store, "v2", null)));

        store.SaveTable(Samples.Table("VENTES", "AVOIR", "ID"));
        var item = Assert.Single(Versioning.Preview(store, "v2", null).Entry.Items);
        Assert.Equal("VENTES.AVOIR", item.Id);
        Assert.Throws<ArgumentException>(() => Versioning.Preview(store, "v1", null));
    }

    [Fact]
    public void Renaming_a_table_updates_foreign_keys_and_diagrams()
    {
        var store = Samples.Demo();
        var t = store.Table("VENTES.CLIENT")!;
        var input = new TableDef { Schema = t.Schema, Code = "ACHETEUR", Columns = t.Columns, Pk = t.Pk, ForeignKeys = t.ForeignKeys };
        TableEditing.Save(store, "VENTES.CLIENT", input, null);

        Assert.Null(store.Table("VENTES.CLIENT"));
        Assert.Contains(store.Table("VENTES.COMMANDE")!.ForeignKeys, f => f.ParentId == "VENTES.ACHETEUR");
        Assert.Contains(store.Diagram("COMMANDES")!.Tables, x => x.Id == "VENTES.ACHETEUR");
    }

    [Fact]
    public void Deleting_a_table_removes_it_from_diagrams_and_keys()
    {
        var store = Samples.Demo();
        TableEditing.Delete(store, "VENTES.PRODUIT");
        Assert.DoesNotContain(store.Diagrams.SelectMany(d => d.Tables), t => t.Id == "VENTES.PRODUIT");
        Assert.DoesNotContain(store.Tables.SelectMany(t => t.ForeignKeys), f => f.ParentId == "VENTES.PRODUIT");
    }
}
