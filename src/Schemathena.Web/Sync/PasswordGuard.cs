using Microsoft.AspNetCore.Components;
using Schemathena.Core;

namespace Schemathena;

/// <summary>
/// Refuse un mot de passe qui circulerait en clair. L'adresse est celle vue par le navigateur : elle reste juste derrière un relais
/// qui gère le HTTPS. Les mots de passe déjà enregistrés sur le serveur ne sont pas concernés.
/// </summary>
public class PasswordGuard(NavigationManager nav)
{
    /// <summary>Page ouverte en HTTPS, ou depuis la machine hôte (localhost).</summary>
    public bool Allowed => new Uri(nav.Uri) is var u && (u.Scheme == Uri.UriSchemeHttps || u.IsLoopback);

    /// <exception cref="ArgumentException">Mot de passe saisi sur une page non chiffrée.</exception>
    public void Check(string? password)
    {
        if (!string.IsNullOrEmpty(password) && !Allowed) throw new ArgumentException(Texts.Tr("admin.sync.insecure"));
    }
}
