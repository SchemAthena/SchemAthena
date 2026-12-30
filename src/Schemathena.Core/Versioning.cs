namespace Schemathena.Core;

/// <summary>Création d'une version du modèle (même règle pour la ligne de commande et l'administration).</summary>
public static class Versioning
{
    public static VersionPreview Preview(ModelStore store, string? wanted, string? comment)
    {
        var log = store.Log;
        var version = string.IsNullOrWhiteSpace(wanted) ? log.NextVersion(DateTime.Now) : wanted.Trim();
        if (!ChangeLog.IsVersionName(version)) throw new ArgumentException(Texts.Tr("err.versionName", version));
        if (log.Exists(version)) throw new ArgumentException(Texts.Tr("err.versionExists", version));
        var now = Snapshot.Of(store);
        var entry = new ChangeEntry { Version = version, Date = DateTime.Now, Comment = comment?.Trim() ?? "", Tables = now.Tables.Count, Diagrams = now.Diagrams.Count };
        var baseline = log.Baseline();
        if (baseline == null)
        {
            entry.Initial = true;
            return new(version, null, entry, now, Texts.Tr("version.first", entry.Tables, entry.Diagrams));
        }
        var c = ChangeLog.Compare(baseline, now);
        entry.Items = ChangeLog.Merge(baseline.Carried ?? new(), ChangeLog.ToItems(c));
        entry.Undo = VersionUndo.Of(baseline, c);
        int Count(string kind, string op) => entry.Items.Count(i => i.Kind == kind && i.Op == op);
        var summary = Texts.Tr("version.summary", baseline.Version, Count("table", "added"), Count("table", "removed"), Count("table", "modified"), Count("table", "ignored"),
            Count("diagram", "added"), Count("diagram", "removed"), Count("diagram", "modified"));
        return new(version, baseline.Version, entry, now, summary);
    }

    /// <summary>Changements depuis la dernière version, pas encore versionnés ; null s'il n'y en a pas, ou pas encore de version.</summary>
    public static ChangeEntry? Pending(ModelStore store)
    {
        var p = Preview(store, null, null);
        if (p.Entry.Initial || IsEmpty(p)) return null;
        p.Entry.Pending = true;
        return p.Entry;
    }

    public static bool IsEmpty(VersionPreview p) => !p.Entry.Initial && p.Entry.Items.Count == 0;

    /// <summary>Crée la version ; force : même si rien n'a changé.</summary>
    /// <exception cref="ArgumentException">Numéro invalide ou déjà pris.</exception>
    /// <exception cref="InvalidOperationException">Aucun changement depuis la dernière version.</exception>
    public static VersionPreview Create(ModelStore store, string? wanted, string? comment, bool force)
    {
        var p = Preview(store, wanted, comment);
        if (IsEmpty(p) && !force) throw new InvalidOperationException(Texts.Tr("err.noChange"));
        Commit(store, p);
        return p;
    }

    public static void Commit(ModelStore store, VersionPreview p) => store.Log.Commit(p.Entry, p.Now);
}
