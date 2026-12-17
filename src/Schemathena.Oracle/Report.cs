using System.Text;

namespace Schemathena.Oracle;

public static class Report
{
    public static string Write(List<SchemaReport> reports, bool dry)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Rapport de synchro Oracle → modèle{(dry ? " (simulation)" : "")}\n");
        sb.AppendLine($"_{DateTime.Now:yyyy-MM-dd HH:mm}_\n");
        sb.AppendLine("| Schéma | Tables base | Tables modèle | Nouvelles | Absentes de la base | Modifiées | Ignorées |\n|---|---|---|---|---|---|---|");
        foreach (var r in reports) sb.AppendLine($"| {r.Owner} | {r.InDb} | {r.InModel} | {r.Added.Count} | {r.Removed.Count} | {r.Changed.Count} | {r.Ignored.Count} |");
        foreach (var r in reports)
        {
            sb.AppendLine($"\n## {r.Owner}\n");
            sb.AppendLine($"### Nouvelles tables ({r.Added.Count})\n{(r.Added.Count == 0 ? "_aucune_" : string.Join("\n", r.Added.Select(t => "- " + t)))}\n");
            if (r.Excluded.Count > 0) sb.AppendLine($"### Tables techniques exclues ({r.Excluded.Count}) — retirées du modèle\n{string.Join("\n", r.Excluded.Select(t => "- " + t))}\n");
            if (r.Ignored.Count > 0) sb.AppendLine($"### Tables ignorées ({r.Ignored.Count}) — non lues (liste d’exclusion){(r.IgnoredRemoved > 0 ? $", dont {r.IgnoredRemoved} {(dry ? "à retirer" : "retirées")} du modèle" : "")}\n{string.Join("\n", r.Ignored.Order().Select(t => "- " + t))}\n");
            sb.AppendLine($"### Absentes de la base ({r.Removed.Count}){(r.Pruned ? " — supprimées du modèle" : " — conservées dans le modèle")}\n{(r.Removed.Count == 0 ? "_aucune_" : string.Join("\n", r.Removed.Select(t => "- " + t)))}\n");
            sb.AppendLine($"### Tables modifiées ({r.Changed.Count})\n");
            foreach (var (t, lines) in r.Changed.OrderBy(k => k.Key)) { sb.AppendLine($"**{t}**"); foreach (var l in lines) sb.AppendLine("- " + l); sb.AppendLine(); }
        }
        var dir = Path.GetFullPath("reports");   // relatif au dossier d'exécution (racine de la solution)
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, $"sync-{DateTime.Now:yyyyMMdd-HHmmss}{(dry ? "-dry" : "")}.md");
        File.WriteAllText(file, sb.ToString());
        return file;
    }
}
