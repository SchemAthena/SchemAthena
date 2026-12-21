using System.Data.Common;
using System.Security.Cryptography;
using System.Text.Json;
using Hangfire;
using Hangfire.Storage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Schemathena.Core;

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
}

/// <summary>
/// Sources de synchro, dans la collection « sync-sources » du stockage. Cette collection ne fait pas partie du format d'échange :
/// ni exportée, ni remplacée par un import.
/// </summary>
public class SyncSources(ModelStore store, IDataProtectionProvider protection)
{
    public const string Collection = "sync-sources";
    private readonly IDataProtector _protector = protection.CreateProtector("Schemathena.SyncSources.v1");
    private readonly object _lock = new();

    public List<SyncSource> All() => store.Documents.All(Collection)
        .Select(d => { try { return JsonSerializer.Deserialize<SyncSource>(d.Content, ModelStore.Json); } catch (JsonException) { return null; } })
        .OfType<SyncSource>().OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    public SyncSource? Get(string id) => store.Documents.Get(Collection, id) is { } json ? JsonSerializer.Deserialize<SyncSource>(json, ModelStore.Json) : null;

    public void Save(SyncSource s) { lock (_lock) store.Documents.Put(Collection, s.Id, JsonSerializer.Serialize(s, ModelStore.Json)); }

    public void Delete(string id) { lock (_lock) store.Documents.Delete(Collection, id); }

    public void SetPassword(SyncSource s, string? password) => s.Secret = string.IsNullOrEmpty(password) ? null : _protector.Protect(password);

    /// <exception cref="InvalidOperationException">Clés de chiffrement perdues ou changées : le mot de passe doit être saisi à nouveau.</exception>
    public string Password(SyncSource s)
    {
        if (s.Secret == null) return "";
        try { return _protector.Unprotect(s.Secret); }
        catch (CryptographicException) { throw new InvalidOperationException(Texts.Tr("err.secretLost", s.Name)); }
    }

    /// <summary>Met à jour le résultat de la dernière exécution, sans écraser une modification faite entre-temps.</summary>
    public void Record(string id, bool ok, string message)
    {
        lock (_lock)
        {
            if (Get(id) is not { } s) return;
            s.LastRun = DateTime.Now; s.LastOk = ok; s.LastMessage = message;
            Save(s);
        }
    }
}

/// <summary>Planification des synchros avec Hangfire : une tâche récurrente par source active qui a une expression cron.</summary>
public class SyncScheduler(SyncSources sources, IRecurringJobManager jobs, JobStorage storage, ILogger<SyncScheduler> logger) : IHostedService
{
    private const string Prefix = "schemathena-sync:";
    public static string JobId(string sourceId) => Prefix + sourceId;

    /// <exception cref="ArgumentException">Expression cron invalide.</exception>
    public void Apply(SyncSource s)
    {
        if (s.Enabled && !string.IsNullOrWhiteSpace(s.Cron))
            jobs.AddOrUpdate<SyncJob>(JobId(s.Id), j => j.Run(s.Id), s.Cron.Trim(), new RecurringJobOptions { TimeZone = TimeZoneInfo.Local });
        else jobs.RemoveIfExists(JobId(s.Id));
    }

    public void Remove(string sourceId) => jobs.RemoveIfExists(JobId(sourceId));

    /// <summary>Contrôle une expression cron sans rien planifier.</summary>
    public static bool IsValidCron(string cron)
    {
        var format = cron.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Length == 6 ? Cronos.CronFormat.IncludeSeconds : Cronos.CronFormat.Standard;
        try { Cronos.CronExpression.Parse(cron.Trim(), format); return true; } catch (Cronos.CronFormatException) { return false; }
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var list = sources.All();
        // tâches laissées par des sources supprimées (stockage Hangfire persistant de l'hôte)
        using (var connection = storage.GetConnection())
            foreach (var job in connection.GetRecurringJobs().Where(j => j.Id.StartsWith(Prefix) && list.All(s => JobId(s.Id) != j.Id)))
                jobs.RemoveIfExists(job.Id);
        foreach (var s in list)
            try { Apply(s); }
            catch (ArgumentException e) { logger.LogWarning("Synchro « {Name} » non planifiée : {Message}", s.Name, e.Message); }
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>Synchro d'une source enregistrée, exécutée par Hangfire (planifiée ou « Lancer maintenant ») : elle applique au modèle.</summary>
public class SyncJob(SyncSources sources, ModelStore store, IEnumerable<ICatalogConnector> connectors, ILogger<SyncJob> logger)
{
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(timeoutInSeconds: 600)]
    public void Run(string sourceId)
    {
        if (sources.Get(sourceId) is not { } s) return;   // supprimée entre-temps
        try
        {
            var connector = connectors.FirstOrDefault(c => c.Id == s.Connector)
                ?? throw new InvalidOperationException(Texts.Tr("err.unknownConnector", s.Connector, string.Join(", ", connectors.Select(c => c.Id))));
            using var session = connector.Open(new CatalogLogin(s.Address, s.User, sources.Password(s)));
            var reports = CatalogSync.Run(store, session, CatalogSync.ParseSchemas(s.Schemas), dry: false, s.Prune);
            var message = Texts.Tr("sync.jobSummary", reports.Sum(r => r.Added.Count), reports.Sum(r => r.Changed.Count), s.Prune ? reports.Sum(r => r.Removed.Count) : 0, reports.Count(r => r.Unreadable));
            sources.Record(s.Id, true, message);
            logger.LogInformation("Synchro « {Name} » : {Message}", s.Name, message);
        }
        catch (Exception e) when (e is DbException or InvalidOperationException or ArgumentException or IOException or TimeoutException)
        {
            sources.Record(s.Id, false, e.Message);
            logger.LogWarning("Synchro « {Name} » en échec : {Message}", s.Name, e.Message);
            throw;   // visible aussi comme échec dans Hangfire
        }
    }
}
