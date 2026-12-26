namespace Schemathena.Core;

/// <summary>Un motif de tables ignorées par la synchro : son schéma et le commentaire écrit juste au-dessus dans la liste.</summary>
public sealed record IgnoreRule(string Schema, string Pattern, string Comment = "");
