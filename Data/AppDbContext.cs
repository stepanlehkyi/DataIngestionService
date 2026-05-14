using Microsoft.EntityFrameworkCore;

namespace DataIngestionService.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<IngestedTransaction> IngestedTransactions => Set<IngestedTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var e = modelBuilder.Entity<IngestedTransaction>();
        e.ToTable("ingested_transactions");
        e.HasKey(x => x.Id);
        e.Property(x => x.CustomerId).HasMaxLength(256).IsRequired();
        e.Property(x => x.OccurredAtUtc).IsRequired();
        e.Property(x => x.Amount).HasPrecision(18, 4);
        e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        e.Property(x => x.SourceChannel).HasMaxLength(128).IsRequired();
        e.Property(x => x.Fingerprint).HasMaxLength(64).IsRequired();
        e.Property(x => x.CreatedAtUtc).IsRequired();
        e.HasIndex(x => x.Fingerprint).IsUnique();
        e.HasIndex(x => new { x.CustomerId, x.OccurredAtUtc });
    }
}
