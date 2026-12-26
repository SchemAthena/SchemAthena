namespace Schemathena.Core;

/// <summary>Accès à une base, le temps d'une synchro : jamais enregistré ni journalisé.</summary>
public sealed class CatalogLogin(string address, string user, string password)
{
    public string Address { get; } = address;
    public string User { get; } = user;
    public string Password { get; } = password;
}
