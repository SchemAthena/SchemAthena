using Schemathena.Core;
using Schemathena.Oracle;

namespace Schemathena.App.Commands;

/// <summary>Synchro du modèle avec le catalogue Oracle (lecture seule) ou des CSV déjà extraits.</summary>
internal static class SyncCommand
{
    public static int Oracle(ModelStore store, string user, string password, string connect, string schemas, bool dry, bool prune)
    {
        using var src = new OracleRows(user, password, connect);
        Console.WriteLine(Texts.Tr("cli.connected", src.ServerVersion));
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
                Console.WriteLine("  ⚠ " + Texts.Tr("cli.noTableVisible", owner));
                continue;
            }
            SchemaReport r = null!;
            store.Batch(() => r = Merger.Apply(store, owner, db, ignore, ignored, dry, prune));   // tout le schéma, ou rien
            reports.Add(r);
            Console.WriteLine("  " + Texts.Tr("cli.syncCounts", r.InDb, r.InModel, r.Ignored.Count) + (r.IgnoredRemoved > 0 ? Texts.Tr(dry ? "sync.ignoredToRemove" : "sync.ignoredRemoved", r.IgnoredRemoved) : ""));
            Console.WriteLine("  " + Texts.Tr("cli.syncChanges", r.Added.Count, r.Removed.Count, r.Removed.Count > 0 ? Texts.Tr(r.Pruned ? "cli.pruned" : "cli.kept") : "", r.Changed.Count, r.OtherUpdates) + (r.Excluded.Count > 0 ? Texts.Tr("cli.excluded", r.Excluded.Count) : ""));
        }
        var file = Report.Write(reports, dry);
        Console.WriteLine("\n" + Texts.Tr(dry ? "cli.dryDone" : "cli.syncDone", file));
        return 0;
    }
}
