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

    [Fact]
    public void Deleting_the_latest_version_attaches_its_changes_to_the_previous_one()
    {
        var store = ThreeVersions();
        Assert.Equal("v2", store.Log.Delete("v3"));
        var v2 = store.Log.All().First();
        Assert.Equal("v2", v2.Version);
        // B ajoutée en v2 puis supprimée en v3 : disparaît ; A modifiée deux fois ; C ajoutée
        Assert.Contains(v2.Items, i => i.Id == "S.C" && i.Op == "added");
        Assert.DoesNotContain(v2.Items, i => i.Id == "S.B");
        Assert.Equal(2, v2.Items.Single(i => i.Id == "S.A").Lines.Count);
        Assert.Equal(2, v2.Tables);
        // le modèle n'est pas touché, et le prochain delta part de l'état actuel
        Assert.Equal(2, store.Tables.Count);
        Assert.Equal("v2", store.Log.Baseline()!.Version);
        Assert.True(Versioning.IsEmpty(Versioning.Preview(store, "v4", null)));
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
