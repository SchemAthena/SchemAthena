namespace Schemathena;

/// <summary>
/// Base à synchroniser, enregistrée dans l'onglet Synchro : à la demande ou selon une planification (expression cron).
/// Le mot de passe n'est jamais rendu par l'API ; il est chiffré avec la protection des données d'ASP.NET Core.
/// </summary>
public class SyncSource
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Connector { get; set; } = "";
    public string Address { get; set; } = "";
    public string User { get; set; } = "";
    public string Schemas { get; set; } = "";
    public bool Prune { get; set; }
    /// <summary>Expression cron (« 0 3 * * * » : chaque nuit à 3 h) ; vide = à la demande seulement.</summary>
    public string? Cron { get; set; }
    public bool Enabled { get; set; } = true;
    public DateTime? LastRun { get; set; }
    public bool? LastOk { get; set; }
    public string? LastMessage { get; set; }
    /// <summary>Mot de passe chiffré (IDataProtector) : illisible sans les clés du serveur, absent des exports.</summary>
    public string? Secret { get; set; }

    /// <summary>Même type de base, même adresse et même compte : le mot de passe enregistré y est valable.</summary>
    public bool Reaches(string connector, string address, string user) => Connector == connector && Address == address && User == user;
}
