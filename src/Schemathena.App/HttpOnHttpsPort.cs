using System.Buffers;
using System.IO.Pipelines;
using System.Text;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace Schemathena.App;

/// <summary>
/// Requête HTTP reçue sur un port HTTPS (lien de Docker Desktop, adresse tapée en http://) : renvoyée vers https:// à la même adresse.
/// Sans cela, le navigateur n'affiche qu'une erreur de connexion. Rien d'autre n'est jamais répondu en clair.
/// </summary>
public static class HttpOnHttpsPort
{
    private const byte TlsHandshake = 0x16;   // premier octet d'une connexion TLS
    private const int MaxHeaders = 16 * 1024;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);   // comme la négociation TLS de Kestrel

    /// <summary>À placer sur les réglages communs des adresses : Kestrel ajoute TLS ensuite, donc après cette étape.</summary>
    public static void Redirect(ListenOptions listen)
    {
        var server = new Lazy<IServer>(() => listen.ApplicationServices.GetRequiredService<IServer>());
        listen.Use(next => async connection =>
        {
            if (!IsHttps(server.Value, connection) || await StartsWithTls(connection)) await next(connection);
        });
    }

    /// <summary>Une adresse http:// (derrière un relais, par exemple) n'est pas concernée.</summary>
    private static bool IsHttps(IServer server, ConnectionContext connection) =>
        connection.LocalEndPoint is System.Net.IPEndPoint local && server.Features.Get<IServerAddressesFeature>() is { } feature
        && feature.Addresses.Select(BindingAddress.Parse).Any(a => a.Port == local.Port && a.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase));

    /// <summary>Vrai si la connexion peut continuer en TLS ; sinon, la réponse est déjà envoyée.</summary>
    private static async Task<bool> StartsWithTls(ConnectionContext connection)
    {
        var input = connection.Transport.Input;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(connection.ConnectionClosed);
        timeout.CancelAfter(Timeout);
        try
        {
            while (true)
            {
                var read = await input.ReadAsync(timeout.Token);
                var buffer = read.Buffer;
                if (!buffer.IsEmpty && buffer.FirstSpan[0] == TlsHandshake)
                {
                    input.AdvanceTo(buffer.Start);   // rien n'est consommé : TLS relit tout
                    return true;
                }
                var text = Encoding.Latin1.GetString(buffer.Slice(0, Math.Min(buffer.Length, MaxHeaders)));
                var end = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                if (end < 0 && !read.IsCompleted && buffer.Length < MaxHeaders)
                {
                    input.AdvanceTo(buffer.Start, buffer.End);
                    continue;
                }
                input.AdvanceTo(buffer.End);
                if (end >= 0) await Answer(connection.Transport.Output, Location(text[..end]));
                return false;
            }
        }
        catch (Exception e) when (e is OperationCanceledException or IOException) { return false; }   // visiteur parti ou muet
    }

    private static async Task Answer(PipeWriter output, string? location)
    {
        var status = location != null ? $"307 Temporary Redirect\r\nLocation: {location}" : "400 Bad Request";
        await output.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"));
        await output.CompleteAsync();
    }

    /// <summary>Adresse en https:// d'une requête, d'après sa première ligne et son en-tête Host ; null si elle n'est pas lisible.</summary>
    public static string? Location(string headers)
    {
        var lines = headers.Split("\r\n");
        var request = lines[0].Split(' ');
        var host = lines.Skip(1).FirstOrDefault(l => l.StartsWith("Host:", StringComparison.OrdinalIgnoreCase))?["Host:".Length..].Trim();
        if (request.Length != 3 || !request[1].StartsWith('/') || string.IsNullOrEmpty(host) || host.AsSpan().ContainsAny("/\\@?# ")) return null;
        // AbsoluteUri est toujours en ASCII, sans retour à la ligne : rien ne peut s'ajouter aux en-têtes de la réponse
        return Uri.TryCreate($"https://{host}{request[1]}", UriKind.Absolute, out var uri) ? uri.AbsoluteUri : null;
    }
}
