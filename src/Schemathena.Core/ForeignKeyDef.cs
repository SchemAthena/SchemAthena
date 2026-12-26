namespace Schemathena.Core;

/// <summary>Clé étrangère, portée par la table enfant.</summary>
public class ForeignKeyDef
{
    public string Name { get; set; } = "";
    public string ParentSchema { get; set; } = "";
    public string ParentTable { get; set; } = "";
    public List<FkColumn> Columns { get; set; } = new();
    public string OnDelete { get; set; } = "";
    public string ParentId => ParentSchema + "." + ParentTable;
}
