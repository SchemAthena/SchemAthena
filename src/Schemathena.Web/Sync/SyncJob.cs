using Hangfire;
using Microsoft.Extensions.Logging;
using Schemathena.Core;

namespace Schemathena;

/// <summary>Synchro planifiée d'une base enregistrée, exécutée par Hangfire : elle applique au modèle.</summary>
public class SyncJob(SyncSources sources, SyncRunner runner, ILogger<SyncJob> logger)
{
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(timeoutInSeconds: 600)]
    public void Run(string sourceId)
    {
        if (sources.Get(sourceId) is not { } s) return;   // supprimée entre-temps
        try
        {
            var reports = runner.Run(s, password: null, s.Schemas, s.Prune, apply: true);
            var message = Texts.Tr("sync.jobSummary", reports.Sum(r => r.Added.Count), reports.Sum(r => r.Changed.Count), s.Prune ? reports.Sum(r => r.Removed.Count) : 0, reports.Count(r => r.Unreadable));
            sources.Record(s.Id, true, message);
            logger.LogInformation("Synchro « {Name} » : {Message}", s.Name, message);
        }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException)
        {
            sources.Record(s.Id, false, e.Message);
            logger.LogWarning("Synchro « {Name} » en échec : {Message}", s.Name, e.Message);
            throw;   // visible aussi comme échec dans Hangfire
        }
    }
}
