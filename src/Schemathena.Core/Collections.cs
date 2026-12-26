namespace Schemathena.Core;

public static class Collections
{
    public const string Tables = "tables", Diagrams = "diagrams", DiagramVersions = "diagram-versions", Versions = "versions", Ignore = "ignore", Settings = "settings";
    /// <summary>Réglages admis dans la collection Settings (un fichier « nom.json » chacun).</summary>
    public static readonly string[] SettingNames = ModelSettings.All.Select(s => s.Name).ToArray();
    public static readonly string[] All = { Tables, Diagrams, DiagramVersions, Versions, Ignore, Settings };
}
