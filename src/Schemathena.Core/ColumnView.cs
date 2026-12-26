namespace Schemathena.Core;

public record ColumnView(string Code, string Label, string Type, bool Pk, string Kind, bool Mandatory, string Comment);
