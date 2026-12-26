namespace Schemathena.Core;

/// <summary>Synchro du modèle avec une base, commune à la ligne de commande et à l'administration.</summary>
public static class CatalogSync
{
    public static string[] ParseSchemas(string? schemas) =>
        (schemas ?? "").Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>Lit tous les schémas, puis les fusionne : tout est écrit, ou rien. Un schéma sans table visible est laissé tel quel.</summary>
    public static List<SchemaReport> Run(ModelStore store, ICatalogSession session, IEnumerable<string> schemas, bool dry, bool prune)
    {
        var ignore = store.Ignore;
        var read = schemas.Select(name =>
        {
            var ignored = new List<string>();
            return (name, tables: session.Read(name, ignore, ignored), ignored);
        }).ToList();

        var reports = new List<SchemaReport>();
        store.Batch(() =>
        {
            // copie de travail : en cas d'échec, le modèle en mémoire reste celui de la base
            var work = new ModelStore(store.Documents);
            foreach (var (name, tables, ignored) in read)
            {
                // Garde-fou : une lecture vide (droits insuffisants) ne doit jamais vider le modèle.
                var report = tables.Count == 0
                    ? new SchemaReport { Owner = SchemaNames.Normalize(name), Unreadable = true }
                    : Merger.Apply(work, name, tables, ignore, ignored, dry, prune);
                report.Source = name;
                reports.Add(report);
            }
        });
        if (!dry) store.Load();
        return reports;
    }
}
