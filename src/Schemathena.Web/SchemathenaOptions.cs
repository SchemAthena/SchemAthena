using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Schemathena.Core;
using Schemathena.Data;

namespace Schemathena;

/// <summary>Réglages, lus dans la section « Schemathena » de la configuration puis ajustables en code.</summary>
public class SchemathenaOptions
{
    public const string Section = "Schemathena";
    /// <summary>Moteur de base : « sqlite », ou un fournisseur enregistré avec DatabaseProviders.Register.</summary>
    public string Provider { get; set; } = "sqlite";
    /// <summary>Chaîne de connexion ; vide = fichier schemathena.db dans DataDirectory.</summary>
    public string? ConnectionString { get; set; }
    /// <summary>Dossier de la base embarquée, relatif à la racine de l'application.</summary>
    public string DataDirectory { get; set; } = "data";
    public EditingMode Editing { get; set; } = EditingMode.Local;
    /// <summary>Qui, parmi ceux qui peuvent modifier, peut lancer une synchro depuis le site : elle ouvre une connexion du serveur vers l'adresse saisie.</summary>
    public EditingMode Sync { get; set; } = EditingMode.Local;
    /// <summary>Rien n'est servi en HTTP : toute requête non chiffrée est redirigée vers HTTPS. Un relais qui gère le HTTPS doit envoyer X-Forwarded-Proto.</summary>
    public bool RequireHttps { get; set; } = true;
    /// <summary>Langue de l'interface par défaut : « fr » ou « en ». Chaque visiteur peut en changer depuis l'en-tête (cookie).</summary>
    public string Language { get; set; } = "fr";
    /// <summary>Règle propre à l'hôte, prioritaire sur Editing : ctx => ctx.User.IsInRole("dba").</summary>
    public Func<HttpContext, bool>? CanEdit { get; set; }
    /// <summary>Stockage fourni par l'hôte, à la place d'une base.</summary>
    public IDocumentStore? Store { get; set; }
    /// <summary>
    /// SchemAthena configure lui-même Hangfire (stockage en mémoire, serveur de tâches) pour les synchros planifiées.
    /// false si l'hôte a déjà son Hangfire : les tâches sont alors ajoutées au sien.
    /// </summary>
    public bool ConfigureHangfire { get; set; } = true;
    /// <summary>
    /// Dossier des clés qui chiffrent les mots de passe des sources de synchro, relatif à la racine de l'application ;
    /// vide = « keys » dans DataDirectory. Sans effet si l'hôte a configuré la protection des données (PersistKeysTo…).
    /// </summary>
    public string? KeysDirectory { get; set; }

    public IDocumentStore OpenStore(string root)
    {
        if (Store != null) return Store;
        if (!string.IsNullOrWhiteSpace(ConnectionString)) return DatabaseProviders.Open(Provider, ConnectionString);
        if (!Provider.Equals("sqlite", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(Texts.Tr("err.connectionString", Provider, Section));
        string file = Path.Combine(root, DataDirectory, "schemathena.db"), old = Path.Combine(root, DataDirectory, "structuradb.db");
        return DatabaseProviders.OpenSqliteFile(!File.Exists(file) && File.Exists(old) ? old : file);   // base d'avant le changement de nom
    }

    /// <summary>Refuse les réglages de l'ancienne section « StructuraDB » : ignorés en silence, ils pourraient ouvrir la modification.</summary>
    public static void RejectOldSection(IConfiguration configuration)
    {
        if (configuration.GetSection("StructuraDB").Exists())
            throw new InvalidOperationException(Texts.Tr("err.oldSection", Section));
    }
}
