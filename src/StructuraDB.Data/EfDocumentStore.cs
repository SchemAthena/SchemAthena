using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using StructuraDB.Core;

namespace StructuraDB.Data;

public class DocumentRow
{
    public string Collection { get; set; } = "";
    public string KeyUpper { get; set; } = "";   // clé en majuscules : unicité identique sur toutes les bases
    public string Key { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime Updated { get; set; }
}

public class StructuraDbContext(DbContextOptions<StructuraDbContext> options) : DbContext(options)
{
    public DbSet<DocumentRow> Documents => Set<DocumentRow>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        var d = b.Entity<DocumentRow>();
        d.ToTable("StructuraDocuments");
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
            throw new InvalidOperationException($"Base « {provider} » inconnue. Disponibles : {string.Join(", ", All.Keys)}.");
        var options = new DbContextOptionsBuilder<StructuraDbContext>();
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
    private readonly DbContextOptions<StructuraDbContext> _options;
    private readonly object _lock = new();
    private StructuraDbContext? _batch;

    public EfDocumentStore(DbContextOptions<StructuraDbContext> options)
    {
        _options = options;
        using var db = new StructuraDbContext(options);
        // base neuve : tout est créé ; base existante partagée avec d'autres tables : seule la nôtre est ajoutée
        if (db.Database.EnsureCreated()) return;
        try { _ = db.Documents.Any(); }
        catch (Exception) { db.GetService<IRelationalDatabaseCreator>().CreateTables(); }
    }

    private T Use<T>(Func<StructuraDbContext, T> f)
    {
        lock (_lock)
        {
            if (_batch != null) return f(_batch);
            using var db = new StructuraDbContext(_options);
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
            using var db = new StructuraDbContext(_options);
            using IDbContextTransaction tx = db.Database.BeginTransaction();
            _batch = db;
            try { action(); tx.Commit(); }
            finally { _batch = null; }
        }
    }
}
