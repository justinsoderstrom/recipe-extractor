using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RecipeExtractor.Modules.Ingestion.Jobs;

namespace RecipeExtractor.Modules.Ingestion.Persistence;

/// <summary>
/// The Ingestion module's own DbContext. Each module owns its tables (prefixed with the
/// module name) and no other module queries them directly.
/// </summary>
internal sealed class IngestionDbContext(DbContextOptions<IngestionDbContext> options) : DbContext(options)
{
    public DbSet<ExtractionJob> Jobs => Set<ExtractionJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var job = modelBuilder.Entity<ExtractionJob>();
        job.ToTable("ingestion_jobs");
        job.HasKey(j => j.Id);
        job.Property(j => j.SourceUrl).HasMaxLength(2048);
        job.Property(j => j.Platform).HasMaxLength(32);
        job.Property(j => j.Status).HasConversion<string>().HasMaxLength(32);
        job.Property(j => j.Message).HasMaxLength(1024);
        job.Property(j => j.DocumentPath).HasMaxLength(1024);
        job.HasIndex(j => new { j.Status, j.CreatedAt });
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite has no native DateTimeOffset type, so EF can't sort or compare it in SQL.
        // Storing it as a long keeps ORDER BY working (all values here are UTC).
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }
}
