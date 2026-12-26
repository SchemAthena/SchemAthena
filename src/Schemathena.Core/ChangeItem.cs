namespace Schemathena.Core;

public class ChangeItem
{
    public string Kind { get; set; } = "table";        // table | diagram
    public string Id { get; set; } = "";               // SCHEMA.TABLE ou code du diagramme
    public string Op { get; set; } = "modified";       // added | removed | modified
    public int Columns { get; set; }                   // nombre de colonnes (table ajoutée)
    public List<string> Lines { get; set; } = new();   // « + … », « - … », « ~ … »
}
