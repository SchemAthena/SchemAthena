using System.Text;
using Schemathena.Components.Dialogs;
using Schemathena.Core;

namespace Schemathena.Tests;

/// <summary>Règles de modification appelées par l'éditeur et l'administration.</summary>
public class EditingTests
{
    [Fact]
    public void Diagram_codes_are_checked_and_unique()
    {
        var store = Samples.Empty();
        DiagramEditing.Create(store, new() { Code = "Été 1" });
        Assert.Throws<ArgumentException>(() => DiagramEditing.Create(store, new() { Code = "ÉTÉ 1" }));
        foreach (var bad in new[] { "", " x", "../x", "a/b", new string('a', 81) }) Assert.Throws<ArgumentException>(() => DiagramEditing.Create(store, new() { Code = bad }));
        Assert.Single(store.Diagrams);
    }

    [Fact]
    public void Renaming_a_diagram_updates_the_links_to_it()
    {
        var store = Samples.Empty();
        DiagramEditing.Create(store, new() { Code = "A" });
        DiagramEditing.Create(store, new()
        {
            Code = "B",
            Shapes = [new() { Id = "1", Type = "diagram", Target = "a" }, new() { Id = "2", Type = "diagram", Target = "Z" }, new() { Id = "3", Type = "url", Target = "A" }],
        });
        DiagramEditing.Rename(store, "A", "C");
        store.Load();   // relu depuis le stockage : la mise à jour est bien enregistrée
        Assert.Equal(["C", "Z", "A"], store.Diagram("B")!.Shapes!.Select(s => s.Target));
    }

    [Fact]
    public void Diagrams_are_renamed_and_deleted()
    {
        var store = Samples.Empty();
        DiagramEditing.Create(store, new() { Code = "A" });
        DiagramEditing.Create(store, new() { Code = "B" });
        Assert.Throws<ArgumentException>(() => DiagramEditing.Rename(store, "A", "b"));
        Assert.Throws<ArgumentException>(() => DiagramEditing.Rename(store, "Z", "Y"));
        DiagramEditing.Rename(store, "A", "C");
        DiagramEditing.Delete(store, "B");
        Assert.Equal(["C"], store.Diagrams.Select(d => d.Code));
        Assert.Throws<ArgumentException>(() => DiagramEditing.Delete(store, "B"));
    }

    [Fact]
    public void Saving_keeps_the_case_of_the_existing_code()
    {
        var store = Samples.Empty();
        DiagramEditing.Create(store, new() { Code = "Main" });
        DiagramEditing.Save(store, "MAIN", new() { Code = "MAIN", Name = "x" });
        Assert.Equal(("Main", "x"), (store.Diagrams.Single().Code, store.Diagrams.Single().Name));
    }

    [Fact]
    public void Settings_are_checked_before_being_saved()
    {
        var store = Samples.Empty();
        Assert.Throws<ArgumentException>(() => ModelSettings.Save(store, "unknown", "{}"));
        Assert.Throws<ArgumentException>(() => ModelSettings.Save(store, SchemaNames.Setting, "{ not json"));
        Assert.Equal("", ModelSettings.Read(store, SchemaNames.Setting));
        ModelSettings.Save(store, SchemaNames.Setting, """{ "A": "B" }""");
        Assert.Equal("B", SchemaNames.Normalize("a"));
        ModelSettings.Save(store, SchemaNames.Setting, " ");
        Assert.Equal("A", SchemaNames.Normalize("a"));
    }

    [Fact]
    public void Import_refuses_what_is_not_a_model()
    {
        var store = Samples.Demo();
        var tables = store.Tables.Count;
        Assert.Throws<ArgumentException>(() => ModelImport.Run(store, new MemoryStream(Encoding.UTF8.GetBytes("no zip")), replace: true));
        Assert.Throws<ArgumentException>(() => ModelImport.Run(store, new MemoryStream(Exchange.Zip(new MemoryDocumentStore())), replace: true));
        Assert.Equal(tables, store.Tables.Count);
        var target = Samples.Empty();
        Assert.True(ModelImport.Run(target, new MemoryStream(Exchange.Zip(store.Documents)), replace: false) > 0);
        Assert.Equal(tables, target.Tables.Count);
    }

    [Fact]
    public void Search_wants_every_word_and_related_excludes_the_given_tables()
    {
        var store = Samples.Empty();
        store.SaveTable(Samples.Table("S", "PARENT", "ID"));
        var child = Samples.Table("S", "CHILD", "ID", "P");
        child.Label = "Enfant du parent";
        child.ForeignKeys.Add(new() { ParentSchema = "S", ParentTable = "PARENT", Columns = [new() { Child = "P", Parent = "ID" }] });
        store.SaveTable(child);
        Assert.Equal(["PARENT", "CHILD"], TableSearch.Find(store, "parent", "").Select(t => t.Code));
        Assert.Equal(["CHILD"], TableSearch.Find(store, "parent enfant", "s").Select(t => t.Code));
        Assert.Equal(("CHILD", false), (TableSearch.Related(store, ["S.PARENT"]).Single().Table.Code, TableSearch.Related(store, ["S.PARENT"]).Single().Referenced));
        Assert.Empty(TableSearch.Related(store, ["S.PARENT", "S.CHILD"]));
    }

    [Fact]
    public void A_version_without_change_must_be_forced()
    {
        var store = Samples.Demo();
        Versioning.Create(store, "", "", force: true);
        Assert.Throws<InvalidOperationException>(() => Versioning.Create(store, "", "", force: false));
        var count = store.Log.All().Count;
        Versioning.Create(store, "", "", force: true);
        Assert.Equal(count + 1, store.Log.All().Count);
    }

    [Fact]
    public void A_table_form_left_untouched_changes_nothing()
    {
        foreach (var t in Samples.Demo().Tables)
        {
            var saved = new TableForm(t).ToTable();
            saved.Manual = t.Manual;
            Assert.Empty(TableDiff(t, saved));
        }
    }

    // champs que le formulaire présente (index et autres sont repris par TableEditing.Save)
    private static List<string> TableDiff(TableDef a, TableDef b)
    {
        static string Text(TableDef t) => string.Join("\n",
            t.Columns.Select(c => $"{c.Code}|{c.Type}|{c.Mandatory}|{c.Label}|{c.Comment}|{c.Default}")
            .Concat(t.ForeignKeys.Select(f => $"{f.Name}|{f.ParentId}|{f.OnDelete}|{string.Join(",", f.Columns.Select(c => c.Child + ">" + c.Parent))}"))
            .Append($"{t.Id}|{t.Label}|{t.Comment}|{string.Join(",", t.Columns.Select(c => c.Code).Where(t.Pk.Contains))}"));
        return Text(a) == Text(b) ? [] : [Text(a), Text(b)];
    }

    [Fact]
    public void A_table_form_reports_renamed_columns_and_wrong_keys()
    {
        var form = new TableForm(Samples.Table("S", "T", "A", "B"));
        form.Columns[1].Code = " B2 ";
        form.Columns.Add(new());   // ligne vide : ignorée
        Assert.Equal(new Dictionary<string, string> { ["B"] = "B2" }, form.Renamed());
        Assert.Equal(["A", "B2"], form.ToTable().Columns.Select(c => c.Code));
        form.Keys.Add(new() { Parent = "NOSCHEMA" });
        Assert.Throws<ArgumentException>(form.ToTable);
        form.Keys[0].Parent = "S.P"; form.Keys[0].Local = "A, B2"; form.Keys[0].Target = "ID";
        Assert.Throws<ArgumentException>(form.ToTable);
        form.Keys[0].Target = "ID, ID2";
        Assert.Equal(2, form.ToTable().ForeignKeys.Single().Columns.Count);
    }
}
