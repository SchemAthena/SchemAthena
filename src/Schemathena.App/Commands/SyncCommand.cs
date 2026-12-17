using Schemathena.Core;
using Schemathena.Oracle;

namespace Schemathena.App.Commands;

/// <summary>Synchro du modèle avec le catalogue Oracle (lecture seule) ou des CSV déjà extraits.</summary>
internal static class SyncCommand
{
    public static int Oracle(ModelStore store, string user, string password, string connect, string schemas, bool dry, bool prune)
    {
        using var src = new OracleRows(user, password, connect);
        Console.WriteLine("Connecté — Oracle " + src.ServerVersion);
        return Run(store, src, schemas, dry, prune);
    }

    public static int Csv(ModelStore store, string dir, string schemas, bool dry, bool prune)
    {
        using var src = new CsvRows(dir);
        return Run(store, src, schemas, dry, prune);
    }

    private static int Run(ModelStore store, IRowSource src, string schemas, bool dry, bool prune)
    {
        var ignore = store.Ignore;
        var reports = new List<SchemaReport>();
        foreach (var owner in schemas.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(s => s.ToUpperInvariant()))
        {
            Console.WriteLine($"\n== {owner}{(SchemaNames.Normalize(owner) != owner ? " → " + SchemaNames.Normalize(owner) : "")} ==");
            var ignored = new List<string>();
            var db = CatalogReader.Read(src, owner, ignore, ignored);
            if (db.Count == 0)
            {
                // Garde-fou : une lecture vide (droits insuffisants) ne doit jamais vider le modèle.
                Console.WriteLine($"  ⚠ aucune table visible pour {owner} : droits insuffisants ? Schéma ignoré (reconnectez-vous avec le compte {owner}).");
                continue;
            }
            SchemaReport r = null!;
            store.Batch(() => r = Merger.Apply(store, owner, db, ignore, ignored, dry, prune));   // tout le schéma, ou rien
            reports.Add(r);
            Console.WriteLine($"  base {r.InDb} tables · modèle {r.InModel} tables · {r.Ignored.Count} ignorées{(r.IgnoredRemoved > 0 ? $", dont {r.IgnoredRemoved} {(dry ? "à retirer" : "retirées")} du modèle" : "")}");
            Console.WriteLine($"  + {r.Added.Count} nouvelles · - {r.Removed.Count} absentes de la base{(r.Removed.Count > 0 ? (r.Pruned ? " (supprimées)" : " (conservées, --prune pour les supprimer)") : "")} · ~ {r.Changed.Count} modifiées · {r.OtherUpdates} autres mises à jour{(r.Excluded.Count > 0 ? $" · {r.Excluded.Count} tables techniques exclues (C$, E$, I$…)" : "")}");
        }
        var file = Report.Write(reports, dry);
        Console.WriteLine($"\n{(dry ? "Simulation (rien d'écrit dans le modèle)." : "Modèle mis à jour.")} Rapport : {file}");
        return 0;
    }
}
