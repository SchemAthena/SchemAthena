namespace Schemathena.Core;

/// <summary>Réglages du modèle (collection Settings, un document JSON chacun). Pour en ajouter un, il suffit de le déclarer ici.</summary>
public static class ModelSettings
{
    public static readonly IReadOnlyList<ModelSetting> All =
    [
        new(SchemaNames.Setting, json => SchemaNames.Parse(json), SchemaNames.Load),
        new(Conventions.Setting, json => Conventions.Parse(json), Conventions.Load),
        new(VersionFormat.Setting, json => VersionFormat.Parse(json), VersionFormat.Load),
    ];

    public static string Read(ModelStore store, string name) => store.Documents.Get(Collections.Settings, name) ?? "";

    /// <summary>Enregistre un réglage puis relit le modèle ; texte vide = valeurs par défaut.</summary>
    /// <exception cref="ArgumentException">Réglage inconnu ou invalide ; rien n'est écrit.</exception>
    public static void Save(ModelStore store, string name, string? json)
    {
        var setting = All.FirstOrDefault(s => s.Name == name) ?? throw new ArgumentException(Texts.Tr("err.invalidSetting", name));
        if (string.IsNullOrWhiteSpace(json)) store.Documents.Delete(Collections.Settings, name);
        else
        {
            try { setting.Check(json); }
            catch (System.Text.Json.JsonException e) { throw new ArgumentException(Texts.Tr("err.invalidSetting", e.Message)); }
            store.Documents.Put(Collections.Settings, name, json);
        }
        store.Load();
    }
}
