using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;
using Schemathena.Core;

namespace Schemathena.Data;

public class DocumentRow
{
    public string Collection { get; set; } = "";
    public string KeyUpper { get; set; } = "";   // clé en majuscules : unicité identique sur toutes les bases
    public string Key { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime Updated { get; set; }
}

public class SchemathenaDbContext(DbContextOptions<SchemathenaDbContext> options) : DbContext(options)
{
    public const string Table = "SchemathenaDocuments";

    public DbSet<DocumentRow> Documents => Set<DocumentRow>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        var d = b.Entity<DocumentRow>();
        d.ToTable(Table);
        d.HasKey(x => new { x.Collection, x.KeyUpper });
        d.Property(x => x.Collection).HasMaxLength(40);
        d.Property(x => x.KeyUpper).HasMaxLength(400);
        d.Property(x => x.Key).HasMaxLength(400);
    }
}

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

/// <summary>Stockage des documents dans une base relationnelle, via EF Core.</summary>
public class EfDocumentStore : IDocumentStore
{
    private readonly DbContextOptions<SchemathenaDbContext> _options;
    private readonly object _lock = new();
    private SchemathenaDbContext? _batch;

    public EfDocumentStore(DbContextOptions<SchemathenaDbContext> options)
    {
        _options = options;
        using var db = new SchemathenaDbContext(options);
        // base neuve : tout est créé ; base existante partagée avec d'autres tables : seule la nôtre est ajoutée
        if (db.Database.EnsureCreated()) return;
        try { _ = db.Documents.Any(); }
        catch (Exception) { if (!RenameOldTable(db)) db.GetService<IRelationalDatabaseCreator>().CreateTables(); }
    }

    /// <summary>Reprend la table d'une base créée quand l'application s'appelait StructuraDB. false = pas d'ancienne table.</summary>
    private static bool RenameOldTable(SchemathenaDbContext db)
    {
        const string old = "StructuraDocuments";
        var probe = "SELECT COUNT(*) FROM " + db.GetService<ISqlGenerationHelper>().DelimitIdentifier(old);
        try { db.Database.ExecuteSqlRaw(probe); }
        catch (Exception) { return false; }
        // l'ancienne table existe : un échec ici doit remonter, pas laisser démarrer sur une table vide
        var rename = new RenameTableOperation { Name = old, NewName = SchemathenaDbContext.Table };
        foreach (var c in db.GetService<IMigrationsSqlGenerator>().Generate([rename])) db.Database.ExecuteSqlRaw(c.CommandText);
        return true;
    }

    private T Use<T>(Func<SchemathenaDbContext, T> f)
    {
        lock (_lock)
        {
            if (_batch != null) return f(_batch);
            using var db = new SchemathenaDbContext(_options);
            return f(db);
        }
    }

    public IEnumerable<Document> All(string collection, string prefix = "")
    {
        var p = prefix.ToUpperInvariant();
        return Use(db => db.Documents.AsNoTracking()
            .Where(d => d.Collection == collection && d.KeyUpper.StartsWith(p))
            .Select(d => new Document(d.Key, d.Content)).ToList());
    }

    public string? Get(string collection, string key)
    {
        var k = key.ToUpperInvariant();
        return Use(db => db.Documents.AsNoTracking().Where(d => d.Collection == collection && d.KeyUpper == k).Select(d => d.Content).FirstOrDefault());
    }

    public void Put(string collection, string key, string content) => Use(db =>
    {
        var row = db.Documents.Find(collection, key.ToUpperInvariant());
        if (row == null) db.Documents.Add(row = new DocumentRow { Collection = collection, KeyUpper = key.ToUpperInvariant() });
        row.Key = key; row.Content = content; row.Updated = DateTime.UtcNow;
        db.SaveChanges();
        db.ChangeTracker.Clear();
        return 0;
    });

    public void Delete(string collection, string key)
    {
        var k = key.ToUpperInvariant();
        Use(db => db.Documents.Where(d => d.Collection == collection && d.KeyUpper == k).ExecuteDelete());
    }

    public void Batch(Action action)
    {
        lock (_lock)
        {
            if (_batch != null) { action(); return; }
            using var db = new SchemathenaDbContext(_options);
            using IDbContextTransaction tx = db.Database.BeginTransaction();
            _batch = db;
            try { action(); tx.Commit(); }
            finally { _batch = null; }
        }
    }
}
