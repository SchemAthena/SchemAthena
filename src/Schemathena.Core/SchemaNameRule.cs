namespace Schemathena.Core;

/// <summary>Un compte de base (nom ou motif) et le schéma du modèle où le ranger.</summary>
public sealed record SchemaNameRule(string Account, string Schema);
