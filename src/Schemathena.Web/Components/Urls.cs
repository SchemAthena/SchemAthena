namespace Schemathena.Components;

/// <summary>Adresses relatives à la base de l'application (compatible sous-chemin IIS) (noms en français, éléments encodés) : /tables, /tables/SCHEMA/TABLE, /diagrammes/CODE, /historique.</summary>
public static class Urls
{
    public const string Tables = "tables", Diagrams = "diagrammes", History = "historique";
    static string E(string s) => Uri.EscapeDataString(s);

    /// <summary>Fiche d'une table à partir de son identifiant SCHEMA.TABLE.</summary>
    public static string Table(string id)
    {
        var i = id.IndexOf('.');
        return i < 0 ? Tables + "/" + E(id) : $"{Tables}/{E(id[..i])}/{E(id[(i + 1)..])}";
    }

    public static string Editor(string code) => "editeur#" + E(code);

    public static string Diagram(string code) => $"{Diagrams}/{E(code)}";
}
