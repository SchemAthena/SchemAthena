using Schemathena.Core;

namespace Schemathena.App.Commands;

/// <summary>Import et export du modèle : dossier ou archive zip.</summary>
internal static class Transfer
{
    public static int Import(ModelStore store, string source, bool replace)
    {
        IDocumentStore from;
        if (Directory.Exists(source)) from = new FolderDocumentStore(source);
        else if (File.Exists(source)) { using var f = File.OpenRead(source); from = Exchange.Unzip(f); }
        else throw new ArgumentException(Texts.Tr("cli.sourceNotFound", source));
        if (Collections.All.All(c => !from.All(c).Any()))
            throw new ArgumentException(Texts.Tr("cli.nothingToImport", source));
        var n = store.Import(from, replace);
        Console.WriteLine(Texts.Tr("cli.imported", n, store.Tables.Count, store.Diagrams.Count));
        return 0;
    }

    public static int Export(ModelStore store, string target)
    {
        if (target.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            File.WriteAllBytes(target, Exchange.Zip(store.Documents));
            Console.WriteLine(Texts.Tr("cli.exported", Path.GetFullPath(target)));
            return 0;
        }
        var folder = new FolderDocumentStore(target);
        var n = Exchange.Copy(store.Documents, folder);
        File.WriteAllText(Path.Combine(folder.Root, "CHANGELOG.md"), ChangeLog.Markdown(store.Log.All()));
        Console.WriteLine(Texts.Tr("cli.exportedFolder", n, folder.Root));
        return 0;
    }
}
