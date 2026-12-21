using Microsoft.AspNetCore.DataProtection;
using Schemathena.Core;

namespace Schemathena.Tests;

public class SyncSourceTests
{
    [Fact]
    public void Password_is_stored_encrypted_and_kept_out_of_exports()
    {
        var store = Samples.Empty();
        var sources = new SyncSources(store, new EphemeralDataProtectionProvider());
        var s = new SyncSource { Id = "x1", Name = "Prod", Connector = "oracle", Address = "db:1521/PROD", Schemas = "APP" };
        sources.SetPassword(s, "s3cr3t-Pa55");
        sources.Save(s);

        var raw = store.Documents.Get(SyncSources.Collection, "x1")!;
        Assert.DoesNotContain("s3cr3t-Pa55", raw);
        Assert.Equal("s3cr3t-Pa55", sources.Password(sources.Get("x1")!));
        // collection hors du format d'échange : ni exportée, ni effacée par un import « remplacer »
        Assert.DoesNotContain(SyncSources.Collection, Collections.All);
        using var zip = new MemoryStream(Exchange.Zip(store.Documents));
        Assert.Empty(Exchange.Unzip(zip).All(SyncSources.Collection));
    }

    [Fact]
    public void A_password_from_other_keys_asks_to_be_typed_again()
    {
        var store = Samples.Empty();
        var s = new SyncSource { Id = "x1", Name = "Prod" };
        new SyncSources(store, new EphemeralDataProtectionProvider()).SetPassword(s, "pw");
        Assert.Throws<InvalidOperationException>(() => new SyncSources(store, new EphemeralDataProtectionProvider()).Password(s));
    }

    [Theory]
    [InlineData("0 3 * * *", true)]
    [InlineData("*/15 * * * *", true)]
    [InlineData("0 0 3 * * *", true)]   // avec secondes
    [InlineData("chaque nuit", false)]
    [InlineData("61 * * * *", false)]
    public void Cron_expressions_are_checked(string cron, bool valid) => Assert.Equal(valid, SyncScheduler.IsValidCron(cron));
}
