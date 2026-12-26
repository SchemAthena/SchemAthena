namespace Schemathena.Core;

public record FkView(string Name, string Parent, List<string> Columns, List<string> ParentColumns);
