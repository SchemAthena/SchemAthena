using Hangfire;
using Hangfire.Storage;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Schemathena;

/// <summary>Planification avec Hangfire : une tâche récurrente par source active qui a une expression cron.</summary>
public class SyncScheduler(SyncSources sources, IRecurringJobManager jobs, JobStorage storage, ILogger<SyncScheduler> logger) : ISyncScheduler, IHostedService
{
    private const string Prefix = "schemathena-sync:";
    public static string JobId(string sourceId) => Prefix + sourceId;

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
