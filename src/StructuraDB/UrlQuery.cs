using Microsoft.JSInterop;

namespace StructuraDB;

/// <summary>
/// Garde l'adresse de la page à jour avec ses filtres (?schema=VENTES&amp;filtre=…) sans recharger ni empiler l'historique du navigateur :
/// une adresse copiée ou rechargée retrouve l'écran tel qu'il était.
/// </summary>
public class UrlQuery(IJSRuntime js)
{
    /// <summary>Applique les paramètres (valeur vide ou null = paramètre retiré). Renvoie la signature appliquée, à repasser au prochain appel.</summary>
    public async Task<string> Sync(string previous, params (string Key, string? Value)[] kv)
    {
        var sig = string.Join("&", kv.Select(x => x.Key + "=" + x.Value));
        if (sig == previous) return previous;
        try { await js.InvokeVoidAsync("ss.setQuery", kv.ToDictionary(x => x.Key, x => string.IsNullOrEmpty(x.Value) ? null : x.Value)); }
        catch (Exception e) when (e is JSDisconnectedException or ObjectDisposedException or TaskCanceledException or InvalidOperationException) { }
        return sig;
    }
}
