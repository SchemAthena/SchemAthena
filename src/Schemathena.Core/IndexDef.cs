namespace Schemathena.Core;

public class IndexDef
{
    public string Name { get; set; } = "";
    public bool Unique { get; set; }
    public List<string> Columns { get; set; } = new();
}
