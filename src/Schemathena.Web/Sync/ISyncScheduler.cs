namespace Schemathena;

/// <summary>Planification des bases enregistrées.</summary>
public interface ISyncScheduler
{
    /// <summary>Planifie la base, ou retire sa tâche si elle n'a pas (ou plus) de planification active.</summary>
    /// <exception cref="ArgumentException">Expression cron invalide.</exception>
    void Apply(SyncSource s);
    void Remove(string sourceId);
}
