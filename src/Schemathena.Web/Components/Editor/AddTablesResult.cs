namespace Schemathena.Components.Editor;

/// <summary>Réponse d'AddTablesDialog : tables cochées, ou demande d'une nouvelle table dans Schema.</summary>
public record AddTablesResult(IReadOnlyCollection<string> Ids, bool NewTable = false, string Schema = "");
