namespace Schemathena.Tests;

/// <summary>Planification fictive : retient les bases planifiées.</summary>
internal sealed class FakeScheduler : ISyncScheduler
{
    public HashSet<string> Ids { get; } = [];
    public void Apply(SyncSource s) => Ids.Add(s.Id);
    public void Remove(string sourceId) => Ids.Remove(sourceId);
}
