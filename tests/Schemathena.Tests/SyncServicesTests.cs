using Microsoft.AspNetCore.DataProtection;
using Schemathena.Core;

namespace Schemathena.Tests;

/// <summary>Règles des bases enregistrées : saisie, mot de passe, essai et synchro.</summary>
public class SyncServicesTests
{
    private readonly ModelStore _store = Samples.Empty();
    private readonly FakeConnector _connector = new(Samples.Table("S", "T", "A"));
    private readonly FakeScheduler _scheduler = new();
    private readonly SyncSources _sources;
    private readonly SyncRunner _runner;
    private readonly SyncSourceEditor _editor;

    public SyncServicesTests()
    {
        _sources = new(_store, new EphemeralDataProtectionProvider());
        _runner = new([_connector], _sources, _store);
        _editor = new(_sources, _scheduler, _runner);
    }

    private static SyncSourceInput Input(string address = "db1", string password = "") =>
        new() { Name = " Prod ", Connector = "fake", Address = address, User = "me", Password = password, Schemas = "s" };

    [Fact]
    public void A_new_source_is_saved_and_scheduled_then_deleted()
    {
        var s = _editor.Save(null, Input(password: "pw"));
        Assert.Equal(("Prod", "S"), (_sources.Get(s.Id)!.Name, _sources.Get(s.Id)!.Schemas.ToUpperInvariant()));
        Assert.Contains(s.Id, _scheduler.Ids);
        _editor.Delete(s.Id);
        Assert.Null(_sources.Get(s.Id));
        Assert.Empty(_scheduler.Ids);
    }

    [Fact]
    public void The_password_is_kept_only_for_the_same_database_and_account()
    {
        var s = _editor.Save(null, Input(password: "pw"));
        Assert.Equal("pw", _sources.Password(_editor.Save(s.Id, Input())));
        Assert.Null(_editor.Save(s.Id, Input(address: "elsewhere")).Secret);
    }

    [Fact]
    public void The_password_can_be_forgotten()
    {
        var s = _editor.Save(null, Input(password: "pw"));
        var input = Input();
        input.ClearPassword = true;
        Assert.Null(_editor.Save(s.Id, input).Secret);
    }

    [Fact]
    public void Invalid_input_saves_nothing()
    {
        var noName = Input(); noName.Name = " ";
        var badCron = Input(); badCron.Cron = "chaque nuit";
        var badConnector = Input(); badConnector.Connector = "?";
        foreach (var input in new[] { noName, badCron, badConnector }) Assert.Throws<ArgumentException>(() => _editor.Save(null, input));
        Assert.Empty(_sources.All());
        Assert.Throws<ArgumentException>(() => _editor.Save("unknown", Input()));
    }

    [Fact]
    public void A_test_never_sends_the_stored_password_elsewhere()
    {
        var s = _editor.Save(null, Input(password: "pw"));
        _runner.Test(new("fake", "db1", "me", null, s.Id));
        Assert.Equal("pw", _connector.Logins.Single().Password);
        Assert.Throws<ArgumentException>(() => _runner.Test(new("fake", "elsewhere", "me", null, s.Id)));
        Assert.Throws<ArgumentException>(() => _runner.Test(new("fake", "db1", "other", null, s.Id)));
        Assert.Single(_connector.Logins);
    }

    [Fact]
    public void A_run_previews_then_applies()
    {
        var s = _editor.Save(null, Input(password: "pw"));
        var preview = _runner.Run(s, null, "s", prune: false, apply: false);
        Assert.True(SyncReportText.HasChanges(preview));
        Assert.Empty(_store.Tables);
        _runner.Run(s, null, "s", prune: false, apply: true);
        Assert.NotNull(_store.Table("S.T"));
        Assert.False(SyncReportText.HasChanges(_runner.Run(s, null, "s", prune: false, apply: false)));
    }

    [Fact]
    public void A_connection_failure_names_the_connector()
    {
        var s = _editor.Save(null, Input());
        var e = Assert.Throws<InvalidOperationException>(() => _runner.Run(s, null, "broken", prune: false, apply: false));
        Assert.Contains("Fake", e.Message);
    }

    [Fact]
    public void The_report_lists_changes_and_counts_deletions()
    {
        var r = new SchemaReport { Source = "s", Owner = "APP", Pruned = true, Added = ["NEW"], Removed = ["OLD"], Excluded = ["TMP"], IgnoredRemoved = 2 };
        r.Changed["T"] = ["type"];
        Assert.Equal(4, SyncReportText.Deletions([r]));
        var text = SyncReportText.Of([r], applied: false);
        Assert.Contains("== s → APP ==", text);
        foreach (var line in new[] { "  + NEW", "  - OLD", "  - TMP", "  ~ T\n      type" }) Assert.Contains(line, text);
        r.Pruned = false;
        Assert.Equal(3, SyncReportText.Deletions([r]));
    }
}
