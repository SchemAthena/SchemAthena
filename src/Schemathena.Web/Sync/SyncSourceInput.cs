namespace Schemathena;

/// <summary>Valeurs saisies pour une base. Password vide = inchangé ; ClearPassword = l'oublier.</summary>
public class SyncSourceInput
{
    public string Name { get; set; } = "";
    public string Connector { get; set; } = "";
    public string Address { get; set; } = "";
    public string User { get; set; } = "";
    public string Password { get; set; } = "";
    public bool ClearPassword { get; set; }
    public string Schemas { get; set; } = "";
    public bool Prune { get; set; }
    public string Cron { get; set; } = "";
    public bool Enabled { get; set; } = true;

    public static SyncSourceInput Of(SyncSource s) => new()
    {
        Name = s.Name, Connector = s.Connector, Address = s.Address, User = s.User, Schemas = s.Schemas, Prune = s.Prune, Cron = s.Cron ?? "", Enabled = s.Enabled,
    };
}
