using StructuraDB.Core;

namespace StructuraDB.App.Commands;

/// <summary>Fige une version du modèle : delta avec la précédente, puis nouvelle référence.</summary>
internal static class VersionCommand
{
    public static int Run(ModelStore store, List<string> args)
    {
        string? Opt(string name) { var i = args.IndexOf(name); return i >= 0 && i + 1 < args.Count ? args[i + 1] : null; }
        var p = Versioning.Preview(store, Opt("--version"), Opt("--comment"));
        Console.WriteLine(p.Summary);
        if (Versioning.IsEmpty(p) && !args.Contains("--force")) { Console.WriteLine("Aucun changement depuis la dernière version : rien à versionner (--force pour créer quand même)."); return 0; }
        if (args.Contains("--dry-run")) { Console.WriteLine($"Simulation : la version {p.Version} ne serait pas écrite."); return 0; }
        Versioning.Commit(store, p);
        Console.WriteLine($"Version {p.Version} créée.");
        return 0;
    }
}
