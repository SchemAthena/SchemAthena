using System.Text.Json;
using StructuraDB.Core;

namespace StructuraDB.Tests;

public class SettingsTests
{
    [Fact]
    public void Without_setting_schema_names_are_only_uppercased()
    {
        Samples.Empty();
        Assert.Equal("APP_TEST1", SchemaNames.Normalize(" app_test1 "));
    }

    [Theory]
    [InlineData("APP_TEST", "APP")]
    [InlineData("app_dev3", "APP")]
    [InlineData("APP_DEV12", "APP_DEV12")]   // « ? » = un seul caractère
    [InlineData("APP_DEV9", "SPECIAL")]      // le nom exact passe avant le motif
    public void Schema_names_follow_the_setting(string account, string expected)
    {
        Samples.Empty(schemaNames: """{ "APP_TEST": "app", "APP_DEV?": "APP", "APP_DEV9": "SPECIAL" }""");
        Assert.Equal(expected, SchemaNames.Normalize(account));
    }

    [Fact]
    public void Opening_another_model_forgets_the_previous_rules()
    {
        Samples.Empty(schemaNames: """{ "A": "B" }""");
        Samples.Empty();
        Assert.Equal("A", SchemaNames.Normalize("A"));
    }

    [Fact]
    public void Default_conventions_are_generic()
    {
        Samples.Empty();
        var t = Samples.Table("S", "T", "ID", "CREATED_AT", "T_ACTIVE");
        Assert.Equal(new[] { "CREATED_AT" }, t.Columns.Where(t.IsSystem).Select(c => c.Code));
        Assert.False(t.IsReference());
    }

    [Fact]
    public void Conventions_accept_the_table_placeholder()
    {
        Samples.Empty(conventions: """{ "systemColumns": ["{TABLE}_UPD*"], "referenceColumns": ["{TABLE}_ACTIVE"] }""");
        var t = Samples.Table("S", "ITEM", "ITEM_UPDATED", "OTHER_UPDATED", "ITEM_ACTIVE");
        Assert.Equal(new[] { "ITEM_UPDATED" }, t.Columns.Where(t.IsSystem).Select(c => c.Code));
        Assert.True(t.IsReference());
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("""{ "A": "" }""")]
    public void Invalid_schema_names_are_rejected(string json) => Assert.Throws<JsonException>(() => SchemaNames.Parse(json));

    [Theory]
    [InlineData("pas du json")]
    [InlineData("""{ "systemColumns": null }""")]
    [InlineData("""{ "referenceColumns": [" "] }""")]
    public void Invalid_conventions_are_rejected(string json) => Assert.Throws<JsonException>(() => Conventions.Parse(json));
}
