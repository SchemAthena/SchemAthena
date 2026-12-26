using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Schemathena.Core;

namespace Schemathena;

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
