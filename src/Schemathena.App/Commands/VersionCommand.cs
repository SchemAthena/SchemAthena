using Schemathena.Core;

namespace Schemathena.App.Commands;

/// <summary>Fige une version du modèle : delta avec la précédente, puis nouvelle référence.</summary>
internal static class VersionCommand
{
    public static int Run(ModelStore store, List<string> args)
    {
        string? Opt(string name) { var i = args.IndexOf(name); return i >= 0 && i + 1 < args.Count ? args[i + 1] : null; }
        var p = Versioning.Preview(store, Opt("--version"), Opt("--comment"));
        Console.WriteLine(p.Summary);
        if (Versioning.IsEmpty(p) && !args.Contains("--force")) { Console.WriteLine(Texts.Tr("cli.noChange")); return 0; }
        if (args.Contains("--dry-run")) { Console.WriteLine(Texts.Tr("cli.versionDry", p.Version)); return 0; }
        Versioning.Commit(store, p);
        Console.WriteLine(Texts.Tr("admin.versionCreatedToast", p.Version));
        return 0;
    }
}
