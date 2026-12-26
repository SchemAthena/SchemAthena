namespace Schemathena.Core;

public class TableDef
{
    public string Schema { get; set; } = "";
    public string Code { get; set; } = "";
    public string Label { get; set; } = "";
    public string Comment { get; set; } = "";
    /// <summary>Créée dans l'application : la synchro ne la signale pas absente et ne la supprime pas.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Manual { get; set; }
    public List<ColumnDef> Columns { get; set; } = new();
    public List<string> Pk { get; set; } = new();
    public List<IndexDef> Indexes { get; set; } = new();
    public List<ForeignKeyDef> ForeignKeys { get; set; } = new();

    [System.Text.Json.Serialization.JsonIgnore]
    public string Id => Schema + "." + Code;
}
