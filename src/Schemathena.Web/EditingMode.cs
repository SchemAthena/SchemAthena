namespace Schemathena;

/// <summary>Qui peut modifier (éditeur et administration), ou lancer une synchro.</summary>
public enum EditingMode
{
    /// <summary>Seulement depuis la machine qui héberge l'application (défaut).</summary>
    Local,
    /// <summary>Tous ceux qui accèdent à l'application : à réserver à un réseau ou un hôte qui filtre lui-même.</summary>
    Everyone,
    /// <summary>Personne : consultation seule.</summary>
    None,
}
