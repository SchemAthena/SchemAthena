using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;
using Schemathena.Core;

namespace Schemathena.Data;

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
