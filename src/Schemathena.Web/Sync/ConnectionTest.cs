namespace Schemathena;

/// <summary>Connexion à essayer. Password null = celui enregistré avec la base SourceId.</summary>
public record ConnectionTest(string? Connector, string? Address, string? User, string? Password, string? SourceId);
