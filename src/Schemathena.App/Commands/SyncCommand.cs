using Schemathena.Core;
using Schemathena.Oracle;

namespace Schemathena.App.Commands;

/// <summary>Synchro du modèle avec une base (lecture seule), par les mêmes connecteurs que le site, ou avec des CSV déjà extraits.</summary>
internal static class SyncCommand
{
    public static int Database(ModelStore store, string connectorId, string user, Func<string> password, string address, string schemas, bool dry, bool prune)
    {
        var connector = Connectors.All.FirstOrDefault(c => c.Id.Equals(connectorId, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException(Texts.Tr("err.unknownConnector", connectorId, string.Join(", ", Connectors.All.Select(c => c.Id))));
        // ORACLE_PASSWORD pour « oracle », et de même pour les autres
        var secret = Environment.GetEnvironmentVariable(connector.Id.ToUpperInvariant() + "_PASSWORD") ?? password();
        using var session = connector.Open(new CatalogLogin(address, user, secret));
        Console.WriteLine(Texts.Tr("cli.connected", connector.Name, session.ServerVersion));
        return Run(store, session, schemas, dry, prune);
    }

    public static int Csv(ModelStore store, string dir, string schemas, bool dry, bool prune)
    {
        using var session = new RowSession(new CsvRows(dir));
        return Run(store, session, schemas, dry, prune);
    }

    private static int Run(ModelStore store, ICatalogSession session, string schemas, bool dry, bool prune)
    {
        var names = CatalogSync.ParseSchemas(schemas);
        if (names.Length == 0) throw new ArgumentException(Texts.Tr("err.syncFields"));
        var all = CatalogSync.Run(store, session, names, dry, prune);
        foreach (var r in all)
        {
            var owner = r.Source.ToUpperInvariant();
            Console.WriteLine($"\n== {owner}{(r.Owner != owner ? " → " + r.Owner : "")} ==");
            if (r.Unreadable)
            {
                Console.WriteLine("  ⚠ " + Texts.Tr("cli.noTableVisible", owner));
                continue;
            }
            Console.WriteLine("  " + Texts.Tr("cli.syncCounts", r.InDb, r.InModel, r.Ignored.Count) + (r.IgnoredRemoved > 0 ? Texts.Tr(dry ? "sync.ignoredToRemove" : "sync.ignoredRemoved", r.IgnoredRemoved) : ""));
            Console.WriteLine("  " + Texts.Tr("cli.syncChanges", r.Added.Count, r.Removed.Count, r.Removed.Count > 0 ? Texts.Tr(r.Pruned ? "cli.pruned" : "cli.kept") : "", r.Changed.Count, r.OtherUpdates) + (r.Excluded.Count > 0 ? Texts.Tr("cli.excluded", r.Excluded.Count) : ""));
        }
        var file = Report.Write(all.Where(r => !r.Unreadable).ToList(), dry);
        Console.WriteLine("\n" + Texts.Tr(dry ? "cli.dryDone" : "cli.syncDone", file));
        return 0;
    }
}
