namespace Schemathena.Core;

public class DiagramVersion
{
    public string Version { get; set; } = "";
    public DateTime Date { get; set; }
    public string Comment { get; set; } = "";
    public DiagramDef Diagram { get; set; } = new();
}
