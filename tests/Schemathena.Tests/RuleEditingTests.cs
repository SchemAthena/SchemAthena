using Schemathena.Core;

namespace Schemathena.Tests;

public class RuleEditingTests
{
    static MemoryDocumentStore Ignoring(string text, string schema = "S")
    {
        var docs = new MemoryDocumentStore();
        docs.Put(Collections.Ignore, schema, text);
        return docs;
    }

    [Fact]
    public void Ignored_tables_are_listed_with_the_comment_above_them()
    {
        var docs = Ignoring("# en-tête\r\n\r\n# reprises\r\nTMP_*\r\nBACKUP_????\r\n");
        Assert.Equal([new("S", "TMP_*", "reprises"), new("S", "BACKUP_????")], IgnoreEditing.All(docs));
    }

    [Fact]
    public void Editing_an_ignored_table_keeps_its_place_and_the_other_lines()
    {
        var docs = Ignoring("# en-tête\n\n# reprises\nTMP_*\nB");
        IgnoreEditing.Save(docs, new("S", "TMP_*"), new("s", "TEMP_*", "temporaires"));
        Assert.Equal("# en-tête\n\n# temporaires\nTEMP_*\nB", docs.Get(Collections.Ignore, "S"));
        Assert.True(IgnoreList.Load(docs).Matches("S", "temp_1"));
    }

    [Fact]
    public void A_new_pattern_does_not_take_a_trailing_comment()
    {
        var docs = Ignoring("A\n# fin");
        IgnoreEditing.Save(docs, null, new("S", "B"));
        Assert.Equal([new("S", "A"), new("S", "B")], IgnoreEditing.All(docs));
    }

    [Fact]
    public void An_ignored_table_can_change_schema_and_an_empty_list_disappears()
    {
        var docs = Ignoring("A");
        IgnoreEditing.Save(docs, new("S", "A"), new("other", "A"));
        Assert.Null(docs.Get(Collections.Ignore, "S"));
        Assert.Equal([new("OTHER", "A")], IgnoreEditing.All(docs));
        IgnoreEditing.Delete(docs, new("OTHER", "A"));
        Assert.Empty(docs.All(Collections.Ignore));
    }

    [Theory]
    [InlineData("S", "")]
    [InlineData("S", "#A")]
    [InlineData("S", "a")]     // déjà présent
    [InlineData("", "B")]
    [InlineData("TMP_*", "B")]
    public void Invalid_ignored_tables_are_refused(string schema, string pattern)
    {
        var docs = Ignoring("A");
        Assert.Throws<ArgumentException>(() => IgnoreEditing.Save(docs, null, new(schema, pattern)));
        Assert.Equal([new("S", "A")], IgnoreEditing.All(docs));
    }

    [Fact]
    public void A_pattern_removed_meanwhile_cannot_be_edited()
    {
        var docs = Ignoring("A");
        Assert.Throws<ArgumentException>(() => IgnoreEditing.Save(docs, new("S", "GONE"), new("S", "B")));
        Assert.Throws<ArgumentException>(() => IgnoreEditing.Delete(docs, new("S", "GONE")));
        Assert.Equal("A", docs.Get(Collections.Ignore, "S"));
    }

    [Fact]
    public void Conventions_start_from_the_defaults_and_can_be_reset()
    {
        var store = Samples.Empty();
        var defaults = ConventionEditing.All();
        Assert.True(ConventionEditing.IsDefault(store));

        ConventionEditing.Save(store, null, new(ConventionKind.Reference, " IS_ACTIVE "));
        Assert.False(ConventionEditing.IsDefault(store));
        Assert.Equal([.. defaults, new(ConventionKind.Reference, "IS_ACTIVE")], ConventionEditing.All());
        Assert.Throws<ArgumentException>(() => ConventionEditing.Save(store, null, new(ConventionKind.Reference, "is_active")));

        ConventionEditing.Save(store, defaults[0], defaults[0] with { Pattern = "{TABLE}_CRE" });
        Assert.Equal("{TABLE}_CRE", ConventionEditing.All()[0].Pattern);

        foreach (var rule in ConventionEditing.All()) ConventionEditing.Delete(store, rule);
        Assert.Empty(ConventionEditing.All());   // tout retirer n'est pas revenir aux valeurs par défaut

        ConventionEditing.Reset(store);
        Assert.Equal(defaults, ConventionEditing.All());
    }

    [Fact]
    public void Schema_names_keep_their_order_of_priority()
    {
        var store = Samples.Empty(schemaNames: """{ "A*": "one", "AB*": "two" }""");
        Assert.Equal("ONE", SchemaNames.Normalize("ABC"));
        SchemaNameEditing.MoveUp(store, new("AB*", "TWO"));
        Assert.Equal("TWO", SchemaNames.Normalize("ABC"));

        SchemaNameEditing.Save(store, new("AB*", "TWO"), new("AB?", "three"));
        Assert.Equal([new("AB?", "THREE"), new("A*", "ONE")], SchemaNames.Rules);
        Assert.Throws<ArgumentException>(() => SchemaNameEditing.Save(store, null, new("a*", "X")));
        Assert.Throws<ArgumentException>(() => SchemaNameEditing.Save(store, null, new("Z", " ")));

        foreach (var rule in SchemaNames.Rules.ToList()) SchemaNameEditing.Delete(store, rule);
        Assert.Equal("", ModelSettings.Read(store, SchemaNames.Setting));
    }
}
