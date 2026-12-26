using Schemathena.Core;

namespace Schemathena;

/// <summary>Enregistrement et suppression d'une base, avec sa planification.</summary>
public class SyncSourceEditor(SyncSources sources, ISyncScheduler scheduler, SyncRunner runner)
{
    /// <param name="id">Base modifiée ; null pour une création.</param>
    /// <exception cref="ArgumentException">Saisie incomplète ou invalide ; rien n'est enregistré.</exception>
    public SyncSource Save(string? id, SyncSourceInput input)
    {
        var s = id == null ? new SyncSource { Id = Guid.NewGuid().ToString("N")[..12] } : sources.Get(id) ?? throw new ArgumentException(Texts.Tr("err.sourceUnknown"));
        string address = input.Address.Trim(), user = input.User.Trim(), cron = input.Cron.Trim();
        var schemas = CatalogSync.ParseSchemas(input.Schemas);
        if (string.IsNullOrWhiteSpace(input.Name) || address == "" || schemas.Length == 0) throw new ArgumentException(Texts.Tr("err.sourceFields"));
        var connector = runner.Connector(input.Connector);
        if (cron != "" && !SyncScheduler.IsValidCron(cron)) throw new ArgumentException(Texts.Tr("err.cron", cron));

        // une autre base ou un autre compte : l'ancien mot de passe ne doit pas la suivre
        var moved = id != null && !s.Reaches(connector.Id, address, user);
        s.Name = input.Name.Trim(); s.Connector = connector.Id; s.Address = address; s.User = user;
        s.Schemas = string.Join(", ", schemas); s.Prune = input.Prune; s.Cron = cron == "" ? null : cron; s.Enabled = input.Enabled;
        if (input.Password != "") sources.SetPassword(s, input.Password);
        else if (input.ClearPassword || moved) s.Secret = null;
        try { scheduler.Apply(s); }
        catch (ArgumentException e) { throw new ArgumentException(Texts.Tr("err.cron", e.Message)); }
        sources.Save(s);
        return s;
    }

    public void Delete(string id)
    {
        scheduler.Remove(id);
        sources.Delete(id);
    }
}
