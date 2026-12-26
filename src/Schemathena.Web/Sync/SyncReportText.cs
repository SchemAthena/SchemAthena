using Schemathena.Core;

namespace Schemathena;

/// <summary>Compte rendu d'une synchro ou de son aperçu, pour l'administration.</summary>
public static class SyncReportText
{
    public static string Of(IEnumerable<SchemaReport> reports, bool applied) =>
        string.Join("\n", reports.Select(r => "\n" + string.Join("\n", Lines(r, applied))).Prepend(Texts.Tr(applied ? "admin.sync.applied" : "admin.sync.previewDone")));

    /// <summary>Tables que l'application de cet aperçu retirerait du modèle.</summary>
    public static int Deletions(IEnumerable<SchemaReport> reports) => reports.Sum(r => (r.Pruned ? r.Removed.Count : 0) + r.Excluded.Count + r.IgnoredRemoved);

    public static bool HasChanges(IReadOnlyCollection<SchemaReport> reports) =>
        Deletions(reports) > 0 || reports.Any(r => r.Added.Count > 0 || r.Changed.Count > 0 || r.OtherUpdates > 0);

    private static IEnumerable<string> Lines(SchemaReport r, bool applied)
    {
        if (r.Unreadable) return [$"== {r.Source} ==", "! " + Texts.Tr("admin.sync.unreadable")];
        var ignored = Texts.Tr("sync.ignored", r.Ignored.Count) + (r.IgnoredRemoved > 0 ? Texts.Tr(applied ? "sync.ignoredRemoved" : "sync.ignoredToRemove", r.IgnoredRemoved) : "");
        List<string> lines =
        [
            .. Section(Texts.Tr("sync.added", r.Added.Count), r.Added, "+"),
            .. Section(Texts.Tr("sync.changed", r.Changed.Count), r.Changed.OrderBy(c => c.Key).Select(c => string.Join("\n      ", c.Value.Prepend(c.Key))).ToList(), "~"),
            .. Section(Texts.Tr(r.Pruned ? "sync.removedPruned" : "sync.removedKept", r.Removed.Count), r.Removed, r.Pruned ? "-" : "·"),
            .. Section(Texts.Tr("sync.excluded", r.Excluded.Count), r.Excluded, "-"),
            .. Section(ignored, r.Ignored, "·"),
        ];
        if (r.OtherUpdates > 0) lines.Add(Texts.Tr("admin.sync.other", r.OtherUpdates));
        if (lines.Count == 0) lines.Add(Texts.Tr("admin.sync.same"));
        var owner = r.Owner != r.Source.ToUpperInvariant() ? " → " + r.Owner : "";
        return [$"== {r.Source}{owner} ==", Texts.Tr("admin.sync.counts", r.InDb, r.InModel), .. lines];
    }

    private static IEnumerable<string> Section(string title, List<string> items, string sign) => items.Count == 0 ? [] : items.Select(i => $"  {sign} {i}").Prepend(title);
}
