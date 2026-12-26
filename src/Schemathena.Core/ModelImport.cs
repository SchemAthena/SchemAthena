namespace Schemathena.Core;

/// <summary>Import d'une archive zip au format « model/ ».</summary>
public static class ModelImport
{
    /// <returns>Nombre de documents importés.</returns>
    /// <exception cref="ArgumentException">Archive illisible, vide ou au contenu invalide ; rien n'est importé.</exception>
    public static int Run(ModelStore store, Stream archive, bool replace)
    {
        MemoryDocumentStore source;
        try { source = Exchange.Unzip(archive); }
        catch (InvalidDataException) { throw new ArgumentException(Texts.Tr("err.notZip")); }
        if (Collections.All.All(c => !source.All(c).Any())) throw new ArgumentException(Texts.Tr("err.nothingToImport"));
        try { return store.Import(source, replace); }
        catch (System.Text.Json.JsonException e) { throw new ArgumentException(Texts.Tr("err.unreadable", e.Message)); }
    }
}
