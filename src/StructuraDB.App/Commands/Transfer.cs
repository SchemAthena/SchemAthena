using StructuraDB.Core;

namespace StructuraDB.App.Commands;

/// <summary>Import et export du modèle : dossier ou archive zip.</summary>
internal static class Transfer
{
    public static int Import(ModelStore store, string source, bool replace)
    {
        IDocumentStore from;
        if (Directory.Exists(source)) from = new FolderDocumentStore(source);
        else if (File.Exists(source)) { using var f = File.OpenRead(source); from = Exchange.Unzip(f); }
        else throw new ArgumentException("Dossier ou archive introuvable : " + source);
        if (Collections.All.All(c => !from.All(c).Any()))
            throw new ArgumentException("Rien à importer (dossiers « tables/ », « diagrams/ »… attendus) : " + source);
        var n = store.Import(from, replace);
        Console.WriteLine($"Importé : {n} documents. La base contient {store.Tables.Count} tables et {store.Diagrams.Count} diagrammes.");
        return 0;
    }

    public static int Export(ModelStore store, string target)
    {
        if (target.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            File.WriteAllBytes(target, Exchange.Zip(store.Documents));
            Console.WriteLine("Exporté : " + Path.GetFullPath(target));
            return 0;
        }
        var folder = new FolderDocumentStore(target);
        var n = Exchange.Copy(store.Documents, folder);
        File.WriteAllText(Path.Combine(folder.Root, "CHANGELOG.md"), ChangeLog.Markdown(store.Log.All()));
        Console.WriteLine($"Exporté : {n} documents dans {folder.Root}. Les fichiers déjà présents et absents de la base sont conservés.");
        return 0;
    }
}
