namespace Schemathena.Core;

/// <summary>Un réglage du modèle : son nom, son contrôle (JsonException si le texte est invalide) et sa prise en compte.</summary>
public sealed record ModelSetting(string Name, Action<string> Check, Action<IDocumentStore> Load);
