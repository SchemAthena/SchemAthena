namespace Schemathena.Core;

/// <summary>Un motif de colonne des conventions de nommage.</summary>
public sealed record ConventionRule(ConventionKind Kind, string Pattern);
