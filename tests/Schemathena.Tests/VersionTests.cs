using System.Text.Json;
using Schemathena.Core;

namespace Schemathena.Tests;

public class VersionTests
{
    static readonly DateTime Monday = new(2026, 12, 21);   // semaine ISO 52

    [Theory]
    [InlineData("{yy}.{ww}.{n}", "26.52.3")]
    [InlineData("{yyyy}.{MM}.{nn}", "2026.12.03")]
    [InlineData("{yyyy}{MM}{dd}.{n}", "20261221.3")]
    [InlineData("v{n}", "v3")]
    public void Next_number_follows_the_format(string format, string expected)
    {
        var existing = new[] { VersionFormat.Render(format, Monday, 1), VersionFormat.Render(format, Monday, 2), "Init", "baseline" };
        Assert.Equal(expected, VersionFormat.Next(format, Monday, existing));
    }

    [Fact]
    public void Counter_restarts_when_the_rest_of_the_number_changes()
    {
        Assert.Equal("26.52.1", VersionFormat.Next("{yy}.{ww}.{n}", Monday, new[] { "26.51.7" }));
        Assert.Equal("1.8", VersionFormat.Next("1.{n}", Monday, new[] { "1.7", "2.9" }));
    }

    [Fact]
    public void Year_follows_the_iso_week()
    {
        // 31/12/2029 : semaine 1 de 2030
        Assert.Equal("30.1.1", VersionFormat.Render("{yy}.{ww}.{n}", new DateTime(2029, 12, 31), 1));
        Assert.Equal("2029.1", VersionFormat.Render("{yyyy}.{n}", new DateTime(2029, 12, 31), 1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{yy}.{ww}")]          // pas de compteur
    [InlineData("{n}.{n}")]            // deux compteurs
    [InlineData("v {n}")]              // espace interdit
    public void Invalid_formats_are_refused(string format) =>
        Assert.Throws<JsonException>(() => VersionFormat.Check(format));

    [Fact]
    public void Model_versions_use_the_saved_format()
    {
        var store = Samples.Empty();
        store.Documents.Put(Collections.Settings, VersionFormat.Setting, """{ "format": "R{nnn}" }""");
        store.Load();
        Assert.Equal("R001", store.Log.NextVersion(DateTime.Now));
        Versioning.Commit(store, Versioning.Preview(store, null, null));
        Assert.Equal("R002", store.Log.NextVersion(DateTime.Now));
        store.Documents.Delete(Collections.Settings, VersionFormat.Setting);
        store.Load();
    }

    static ModelStore ThreeVersions()
    {
        var store = Samples.Empty();
        store.SaveTable(Samples.Table("S", "A", "ID"));
        Versioning.Commit(store, Versioning.Preview(store, "v1", null));
        Thread.Sleep(5);
        store.SaveTable(Samples.Table("S", "B", "ID"));
        store.SaveTable(Samples.Table("S", "A", "ID", "NAME"));
        Versioning.Commit(store, Versioning.Preview(store, "v2", null));
        Thread.Sleep(5);
        store.DeleteTable("S.B");
        store.SaveTable(Samples.Table("S", "C", "ID"));
        store.SaveTable(Samples.Table("S", "A", "ID", "NAME", "CODE"));
        Versioning.Commit(store, Versioning.Preview(store, "v3", null));
        return store;
    }

    [Fact]
    public void Only_the_latest_version_can_be_deleted()
    {
        var store = ThreeVersions();
        Assert.Throws<InvalidOperationException>(() => store.Log.Delete("v2"));
        Assert.Throws<KeyNotFoundException>(() => store.Log.Delete("v9"));
        Assert.Equal(new[] { "v3", "v2", "v1" }, store.Log.All().Select(v => v.Version));
    }

    static string Doc(ModelStore store, string version) => store.Documents.Get(Collections.Versions, version)!;

    static string Items(ChangeEntry e) => JsonSerializer.Serialize(e.Items.OrderBy(i => i.Kind).ThenBy(i => i.Id));

    /// <summary>Version telle qu'écrite avant la 4.2.0 : sans de quoi revenir à l'état précédent.</summary>
    static void Legacy(ModelStore store, string version)
    {
        var e = store.Log.All().Single(v => v.Version == version);
        e.Undo = null;
        store.Documents.Put(Collections.Versions, version, JsonSerializer.Serialize(e, ModelStore.Json));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Deleting_the_latest_version_puts_its_changes_back_to_pending(bool legacy)
    {
        var store = ThreeVersions();
        if (legacy) Legacy(store, "v3");
        var v2 = Doc(store, "v2"); var v3 = store.Log.All().First();
        Assert.Null(Versioning.Pending(store));

        Assert.Equal("v2", store.Log.Delete("v3"));

        Assert.Equal(v2, Doc(store, "v2"));   // la version précédente n'est pas touchée
        Assert.Equal(2, store.Tables.Count);  // le modèle non plus
        Assert.Equal("v2", store.Log.Baseline()!.Version);
        Assert.Equal(Items(v3), Items(Versioning.Pending(store)!));

        // la version suivante les reprend, une seule fois
        Versioning.Create(store, "v4", null, force: false);
        Assert.Equal(Items(v3), Items(store.Log.All().First()));
        Assert.Null(Versioning.Pending(store));
    }

    [Fact]
    public void Reverted_changes_leave_no_trace_after_a_deletion()
    {
        var store = ThreeVersions();
        store.Log.Delete("v3");
        store.SaveTable(Samples.Table("S", "B", "ID"));
        store.DeleteTable("S.C");
        store.SaveTable(Samples.Table("S", "A", "ID", "NAME"));
        Assert.Null(Versioning.Pending(store));
    }

    [Fact]
    public void A_version_that_took_over_old_pending_changes_can_be_deleted_too()
    {
        var store = ThreeVersions();
        Legacy(store, "v3");
        store.Log.Delete("v3");
        store.SaveTable(Samples.Table("S", "D", "ID"));
        var pending = Items(Versioning.Pending(store)!);
        Versioning.Create(store, "v4", null, force: false);
        Assert.Equal("v2", store.Log.Delete("v4"));
        Assert.Equal(pending, Items(Versioning.Pending(store)!));
    }

    [Fact]
    public void Several_versions_deleted_in_a_row_all_go_back_to_pending()
    {
        var store = ThreeVersions();
        store.Log.Delete("v3");
        Assert.Equal("v1", store.Log.Delete("v2"));
        // B ajoutée puis supprimée : disparaît ; A modifiée deux fois ; C ajoutée
        var items = Versioning.Pending(store)!.Items;
        Assert.Equal(new[] { "S.A", "S.C" }, items.Select(i => i.Id).Order());
        Assert.Equal(2, items.Single(i => i.Id == "S.A").Lines.Count);
    }

    [Fact]
    public void Pending_changes_have_their_own_title_in_the_log()
    {
        var store = ThreeVersions();
        store.SaveTable(Samples.Table("S", "D", "ID"));
        var pending = Versioning.Pending(store)!;
        var text = ChangeLog.Markdown(new() { pending });
        Assert.Contains("## " + Texts.Tr("history.pending"), text);
        Assert.DoesNotContain(pending.Version, text);
        Assert.Contains("S.D", text);
    }

    [Fact]
    public void Nothing_is_pending_before_the_first_version()
    {
        var store = Samples.Empty();
        store.SaveTable(Samples.Table("S", "A", "ID"));
        Assert.Null(Versioning.Pending(store));
    }

    [Fact]
    public void The_first_version_can_be_deleted_once_it_is_the_latest()
    {
        var store = ThreeVersions();
        Assert.Throws<InvalidOperationException>(() => store.Log.Delete("v1"));
        store.Log.Delete("v3");
        store.Log.Delete("v2");
        // seule restante : supprimable ; la prochaine version repart de l'état actuel, modèle intact
        Assert.Null(store.Log.Delete("v1"));
        Assert.Empty(store.Log.All());
        Assert.Null(store.Log.Baseline());
        Assert.Equal(2, store.Tables.Count);
        Assert.True(Versioning.Preview(store, "v4", null).Entry.Initial);
    }
}
