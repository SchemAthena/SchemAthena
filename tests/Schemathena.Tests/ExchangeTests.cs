using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Schemathena.Core;
using Schemathena.Data;

namespace Schemathena.Tests;

public class ExchangeTests
{
    private static List<string> Content(IDocumentStore s) =>
        Collections.All.SelectMany(c => s.All(c).Select(d => $"{c}|{d.Key.ToUpperInvariant()}|{d.Content}")).Order().ToList();

    [Fact]
    public void Demo_model_is_complete()
    {
        var store = Samples.Demo();
        Assert.Equal(8, store.Tables.Count);
        Assert.Equal(2, store.Diagrams.Count);
        Assert.All(store.Tables.SelectMany(t => t.ForeignKeys), f => Assert.NotNull(store.Table(f.ParentId)));
        Assert.All(store.Diagrams.SelectMany(d => d.Tables), t => Assert.NotNull(store.Table(t.Id)));
        Assert.True(store.Table("VENTES.CATEGORIE")!.IsReference());
    }

    [Fact]
    public void Demo_model_history_goes_from_empty_to_version_2()
    {
        var store = Samples.Demo();
        var log = store.Log.All();
        Assert.Equal(new[] { "2", "1", "Init" }, log.Select(v => v.Version));
        Assert.Equal((true, 0), (log[2].Initial, log[2].Tables));
        Assert.Equal(8, log[1].Items.Count(i => i.Kind == "table" && i.Op == "added"));
        Assert.Equal(new[] { "added STOCK.FOURNISSEUR", "modified VENTES.CLIENT", "modified VENTES.PRODUIT", "removed VENTES.PAYS" },
            log[0].Items.Where(i => i.Kind == "table").Select(i => i.Op + " " + i.Id).Order());
        Assert.True(Versioning.IsEmpty(Versioning.Preview(store, "3", null)));   // à régénérer si les tables de démo changent
    }

    [Fact]
    public void Zip_round_trip_keeps_everything_including_settings()
    {
        var store = Samples.Demo();
        Versioning.Commit(store, Versioning.Preview(store, "v1", "départ"));
        var back = Exchange.Unzip(new MemoryStream(Exchange.Zip(store.Documents)));
        Assert.Equal(Content(store.Documents), Content(back));
        Assert.NotNull(back.Get(Collections.Settings, Conventions.Setting));
    }

    [Fact]
    public void Sqlite_round_trip_keeps_everything()
    {
        var dir = Directory.CreateTempSubdirectory("schemathena-tests-");
        try
        {
            var db = new ModelStore(DatabaseProviders.Open("sqlite", $"Data Source={Path.Combine(dir.FullName, "t.db")};Pooling=False"));
            db.Import(Samples.DemoFolder, replace: true);
            Assert.Equal(Content(Samples.DemoFolder), Content(db.Documents));
        }
        finally { dir.Delete(recursive: true); }
    }

    [Fact]
    public void Database_from_before_the_rename_is_adopted()
    {
        var dir = Directory.CreateTempSubdirectory("schemathena-tests-");
        var cs = $"Data Source={Path.Combine(dir.FullName, "structuradb.db")};Pooling=False";
        try
        {
            new ModelStore(DatabaseProviders.Open("sqlite", cs)).Import(Samples.DemoFolder, replace: true);
            using (var db = new SchemathenaDbContext(new DbContextOptionsBuilder<SchemathenaDbContext>().UseSqlite(cs).Options))
                db.Database.ExecuteSqlRaw("ALTER TABLE SchemathenaDocuments RENAME TO StructuraDocuments");

            var options = new SchemathenaOptions { DataDirectory = dir.FullName };
            Assert.Equal(Content(Samples.DemoFolder), Content(options.OpenStore("")));
            Assert.Equal(Content(Samples.DemoFolder), Content(options.OpenStore("")));   // et au démarrage suivant
            Assert.False(File.Exists(Path.Combine(dir.FullName, "schemathena.db")));
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); dir.Delete(recursive: true); }
    }

    [Fact]
    public void Settings_under_the_old_name_are_refused()
    {
        static IConfiguration Config(string key) => new ConfigurationBuilder().AddInMemoryCollection([new(key, "None")]).Build();
        Assert.Throws<InvalidOperationException>(() => SchemathenaOptions.RejectOldSection(Config("StructuraDB:Editing")));
        SchemathenaOptions.RejectOldSection(Config("Schemathena:Editing"));
    }

    [Theory]
    [InlineData(Collections.Tables, "S/T")]
    [InlineData(Collections.Settings, Conventions.Setting)]
    public void Unreadable_import_leaves_the_model_untouched(string collection, string key)
    {
        var store = Samples.Demo();
        var before = Content(store.Documents);
        var bad = new MemoryDocumentStore();
        bad.Put(collection, key, "{ cassé");
        Assert.Throws<JsonException>(() => store.Import(bad, replace: true));
        Assert.Equal(before, Content(store.Documents));
        Assert.Equal(8, store.Tables.Count);
    }

    [Theory]
    [InlineData("tables/../x.json")]
    [InlineData("../tables/S/T.json")]
    [InlineData("tables/S/T.exe")]
    [InlineData("appsettings.json")]
    public void Paths_outside_the_format_are_ignored(string path) => Assert.False(DocumentPaths.TryParse(path, out _, out _));
}
