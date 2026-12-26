namespace Schemathena.Components.Editor;

/// <summary>Tables choisies pour un diagramme ; Created : celle qui vient d'être créée depuis la popup.</summary>
public record TablePick(IReadOnlyCollection<string> Ids, string? Created = null);
