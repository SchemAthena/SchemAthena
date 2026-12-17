namespace Schemathena.Core;

public record VersionPreview(string Version, string? Since, ChangeEntry Entry, Snapshot Now, string Summary);

/// <summary>Création d'une version du modèle (même règle pour la ligne de commande et l'administration).</summary>
public static class Versioning
{
    public static VersionPreview Preview(ModelStore store, string? wanted, string? comment)
    {
        var log = store.Log;
        var version = string.IsNullOrWhiteSpace(wanted) ? log.NextVersion(DateTime.Now) : wanted.Trim();
        if (!ChangeLog.IsVersionName(version)) throw new ArgumentException($"Numéro de version invalide : {version} (lettres, chiffres, . _ - ; ex. 26.51.1 ou Init)");
        if (log.Exists(version)) throw new ArgumentException($"La version {version} existe déjà.");
        var now = Snapshot.Of(store);
        var entry = new ChangeEntry { Version = version, Date = DateTime.Now, Comment = comment?.Trim() ?? "", Tables = now.Tables.Count, Diagrams = now.Diagrams.Count };
        var baseline = log.Baseline();
        if (baseline == null)
        {
            entry.Initial = true;
            return new(version, null, entry, now, $"Première version : état de départ, {entry.Tables} tables, {entry.Diagrams} diagrammes.");
        }
        var c = ChangeLog.Compare(baseline, now);
        entry.Items = ChangeLog.ToItems(c);
        var summary = $"Depuis {baseline.Version} : {c.Added.Count} tables ajoutées · {c.Removed.Count} supprimées · {c.Modified.Count} modifiées · {c.Ignored.Count} ignorées · diagrammes {c.DiagramsAdded.Count} ajoutés, {c.DiagramsRemoved.Count} supprimés, {c.DiagramsModified.Count} modifiés";
        return new(version, baseline.Version, entry, now, summary);
    }

    public static bool IsEmpty(VersionPreview p) => !p.Entry.Initial && p.Entry.Items.Count == 0;

    public static void Commit(ModelStore store, VersionPreview p) => store.Log.Commit(p.Entry, p.Now);
}
