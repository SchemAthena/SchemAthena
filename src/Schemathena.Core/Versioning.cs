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
        entry.Items = ChangeLog.ToItems(c);
        var summary = Texts.Tr("version.summary", baseline.Version, c.Added.Count, c.Removed.Count, c.Modified.Count, c.Ignored.Count, c.DiagramsAdded.Count, c.DiagramsRemoved.Count, c.DiagramsModified.Count);
        return new(version, baseline.Version, entry, now, summary);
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
