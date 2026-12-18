using Schemathena.Core;
using Schemathena.Oracle;

namespace Schemathena.Tests;

public class SyncTests
{
    private static SchemaReport Apply(ModelStore store, bool dry = false, bool prune = false, params TableDef[] db) =>
        Merger.Apply(store, "S", db.ToDictionary(t => t.Code), store.Ignore, new(), dry, prune);

    [Fact]
    public void Sync_updates_structure_but_keeps_labels()
    {
        var store = Samples.Empty();
        var t = Samples.Table("S", "T", "A", "OLD");
        t.Label = "Libellé"; t.Columns[0].Label = "Colonne A";
        store.SaveTable(t);

        var db = Samples.Table("S", "T", "A", "B");
        db.Columns[0].Type = "DATE";
        var report = Apply(store, db: db);

        var result = store.Table("S.T")!;
        Assert.Equal("Libellé", result.Label);
        Assert.Equal(("Colonne A", "DATE"), (result.Columns[0].Label, result.Columns[0].Type));
        Assert.Equal(new[] { "A", "B" }, result.Columns.Select(c => c.Code));
        Assert.True(report.Changed.ContainsKey("T"));
    }

    [Fact]
    public void Dry_run_writes_nothing()
    {
        var store = Samples.Empty();
        Assert.Equal(new[] { "T" }, Apply(store, dry: true, db: Samples.Table("S", "T", "A")).Added);
        Assert.Empty(store.Tables);
    }

    [Fact]
    public void Prune_removes_missing_tables_except_manual_ones()
    {
        var store = Samples.Empty();
        store.SaveTable(Samples.Table("S", "GONE", "A"));
        var manual = Samples.Table("S", "MANUAL", "A");
        manual.Manual = true;
        store.SaveTable(manual);

        Apply(store, prune: true, db: Samples.Table("S", "T", "A"));
        Assert.Equal(new[] { "S.MANUAL", "S.T" }, store.Tables.Select(t => t.Id).Order());
    }

    [Fact]
    public void Prune_is_refused_when_nothing_was_read()
    {
        var store = Samples.Empty();
        store.SaveTable(Samples.Table("S", "T", "A"));
        Apply(store, prune: true);
        Assert.Single(store.Tables);
    }

    /// <summary>Base fictive : un connecteur n'a pas besoin du format Oracle.</summary>
    private sealed class FakeSession(params TableDef[] tables) : ICatalogSession
    {
        public Dictionary<string, TableDef> Read(string schema, IgnoreList ignore, List<string> ignored) =>
            schema == "broken" ? throw new InvalidOperationException("broken")
            : tables.Where(t => t.Schema.Equals(schema, StringComparison.OrdinalIgnoreCase)).ToDictionary(t => t.Code);
        public void Dispose() { }
    }

    [Fact]
    public void Any_connector_can_feed_the_model()
    {
        var store = Samples.Empty();
        store.SaveTable(Samples.Table("EMPTY", "KEPT", "A"));
        var session = new FakeSession(Samples.Table("S", "T", "A"));

        var preview = CatalogSync.Run(store, session, ["s"], dry: true, prune: true)[0];
        Assert.Equal(new[] { "T" }, preview.Added);
        Assert.True(preview.Pruned);   // l'aperçu annonce ce que fera l'application
        Assert.Null(store.Table("S.T"));

        var reports = CatalogSync.Run(store, session, ["s", "empty"], dry: false, prune: true);
        Assert.Equal(new[] { false, true }, reports.Select(r => r.Unreadable));
        Assert.Equal(new[] { "EMPTY.KEPT", "S.T" }, store.Tables.Select(t => t.Id).Order());
        Assert.NotNull(new ModelStore(store.Documents).Table("S.T"));
    }

    [Fact]
    public void Nothing_is_written_when_one_schema_cannot_be_read()
    {
        var store = Samples.Empty();
        Assert.Throws<InvalidOperationException>(() =>
            CatalogSync.Run(store, new FakeSession(Samples.Table("S", "T", "A")), ["S", "broken"], dry: false, prune: false));
        Assert.Empty(store.Tables);
        Assert.Empty(store.Documents.All(Collections.Tables));
    }

    [Fact]
    public void Schema_list_accepts_usual_separators() =>
        Assert.Equal(new[] { "A", "B", "C" }, CatalogSync.ParseSchemas(" A, B;C\na "));

    [Fact]
    public void Csv_catalog_is_read_with_schema_names_and_ignore_list()
    {
        var dir = Directory.CreateTempSubdirectory("schemathena-tests-");
        try
        {
            var owner = dir.CreateSubdirectory("APP_TEST").FullName;
            File.WriteAllText(Path.Combine(owner, "tables.csv"), "TABLE_NAME,TABLE_COMMENT\nITEM,\"Un \"\"article\"\", en vente\"\nTMP_X,\n");
            File.WriteAllText(Path.Combine(owner, "columns.csv"),
                "TABLE_NAME,COLUMN_NAME,DATA_TYPE,DATA_LENGTH,CHAR_LENGTH,CHAR_USED,DATA_PRECISION,DATA_SCALE,NULLABLE,COLUMN_COMMENT\n" +
                "ITEM,ID,NUMBER,22,,,10,0,N,\nITEM,NAME,VARCHAR2,200,50,C,,,Y,\n");
            var store = Samples.Empty(schemaNames: """{ "APP_TEST": "APP" }""");
            store.Documents.Put(Collections.Ignore, "APP", "TMP_*");

            var ignored = new List<string>();
            using var source = new CsvRows(dir.FullName);
            var t = Assert.Single(CatalogReader.Read(source, "APP_TEST", store.Ignore, ignored)).Value;

            Assert.Equal(("APP.ITEM", "Un \"article\", en vente"), (t.Id, t.Comment));
            Assert.Equal(new[] { "NUMBER(10)", "VARCHAR2(50 CHAR)" }, t.Columns.Select(c => c.Type));
            Assert.Equal(new[] { "TMP_X" }, ignored);
        }
        finally { dir.Delete(recursive: true); }
    }
}
