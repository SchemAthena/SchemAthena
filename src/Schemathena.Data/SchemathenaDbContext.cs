using Microsoft.EntityFrameworkCore;

namespace Schemathena.Data;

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
