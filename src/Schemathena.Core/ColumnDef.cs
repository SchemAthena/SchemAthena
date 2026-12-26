namespace Schemathena.Core;

/// <summary>Colonne. Code/Type/Mandatory/Default viennent de la base (synchro) ; Label/Comment sont saisis dans l'application.</summary>
public class ColumnDef
{
    public string Code { get; set; } = "";
    public string Label { get; set; } = "";
    public string Comment { get; set; } = "";
    public string Type { get; set; } = "";
    public bool Mandatory { get; set; }
    public string Default { get; set; } = "";
}
