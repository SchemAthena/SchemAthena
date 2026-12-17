using System.Text;
using Schemathena.Core;

namespace Schemathena.Oracle;

public static class Report
{
    public static string Write(List<SchemaReport> reports, bool dry)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# {Texts.Tr("sync.title")}{(dry ? " " + Texts.Tr("sync.dry") : "")}\n");
        sb.AppendLine($"_{DateTime.Now:yyyy-MM-dd HH:mm}_\n");
        sb.AppendLine(Texts.Tr("sync.tableHead") + "\n|---|---|---|---|---|---|---|");
        foreach (var r in reports) sb.AppendLine($"| {r.Owner} | {r.InDb} | {r.InModel} | {r.Added.Count} | {r.Removed.Count} | {r.Changed.Count} | {r.Ignored.Count} |");
        foreach (var r in reports)
        {
            sb.AppendLine($"\n## {r.Owner}\n");
            sb.AppendLine($"### {Texts.Tr("sync.added", r.Added.Count)}\n{(r.Added.Count == 0 ? "_" + Texts.Tr("sync.none") + "_" : string.Join("\n", r.Added.Select(t => "- " + t)))}\n");
            if (r.Excluded.Count > 0) sb.AppendLine($"### {Texts.Tr("sync.excluded", r.Excluded.Count)}\n{string.Join("\n", r.Excluded.Select(t => "- " + t))}\n");
            if (r.Ignored.Count > 0) sb.AppendLine($"### {Texts.Tr("sync.ignored", r.Ignored.Count)}{(r.IgnoredRemoved > 0 ? Texts.Tr(dry ? "sync.ignoredToRemove" : "sync.ignoredRemoved", r.IgnoredRemoved) : "")}\n{string.Join("\n", r.Ignored.Order().Select(t => "- " + t))}\n");
            sb.AppendLine($"### {Texts.Tr(r.Pruned ? "sync.removedPruned" : "sync.removedKept", r.Removed.Count)}\n{(r.Removed.Count == 0 ? "_" + Texts.Tr("sync.none") + "_" : string.Join("\n", r.Removed.Select(t => "- " + t)))}\n");
            sb.AppendLine($"### {Texts.Tr("sync.changed", r.Changed.Count)}\n");
            foreach (var (t, lines) in r.Changed.OrderBy(k => k.Key)) { sb.AppendLine($"**{t}**"); foreach (var l in lines) sb.AppendLine("- " + l); sb.AppendLine(); }
        }
        var dir = Path.GetFullPath("reports");   // relatif au dossier d'exécution (racine de la solution)
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, $"sync-{DateTime.Now:yyyyMMdd-HHmmss}{(dry ? "-dry" : "")}.md");
        File.WriteAllText(file, sb.ToString());
        return file;
    }
}
