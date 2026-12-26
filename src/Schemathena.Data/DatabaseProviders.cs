using Microsoft.EntityFrameworkCore;

namespace Schemathena.Data;

/// <summary>
/// Choix du moteur de base. SQLite est fourni ; pour une autre base, enregistrer son fournisseur EF Core avant le démarrage :
/// DatabaseProviders.Register("sqlserver", (options, connexion) => options.UseSqlServer(connexion));
/// </summary>
public static class DatabaseProviders
{
    private static readonly Dictionary<string, Action<DbContextOptionsBuilder, string>> All = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sqlite"] = (o, cs) => o.UseSqlite(cs),
    };

    public static void Register(string name, Action<DbContextOptionsBuilder, string> configure) => All[name] = configure;

    public static EfDocumentStore Open(string provider, string connectionString)
    {
        if (!All.TryGetValue(provider, out var configure))
            throw new InvalidOperationException(Schemathena.Core.Texts.Tr("err.unknownProvider", provider, string.Join(", ", All.Keys)));
        var options = new DbContextOptionsBuilder<SchemathenaDbContext>();
        configure(options, connectionString);
        return new EfDocumentStore(options.Options);
    }

    /// <summary>Base SQLite dans un fichier (créé au besoin).</summary>
    public static EfDocumentStore OpenSqliteFile(string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        return Open("sqlite", $"Data Source={Path.GetFullPath(file)}");
    }
}
