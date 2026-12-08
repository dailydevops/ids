namespace NetEvolve.Ids.Benchmarks;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

internal sealed class ComparisonContext(SqliteConnection connection) : DbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseSqlite(connection);

    // The generated convention registers the converter of every NetEvolve.Ids ID of this assembly.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ConfigureNetEvolveIdsBenchmarksIds();

    // StronglyTypedId and Vogen register their converters per property, as their documentation shows.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        _ = modelBuilder.Entity<Entity<int>>().ToTable("RawInt");
        _ = modelBuilder.Entity<Entity<IntId>>().ToTable("IdsInt");
        _ = modelBuilder
            .Entity<Entity<StronglyTypedIntId>>()
            .ToTable("StronglyTypedInt")
            .Property(e => e.Id)
            .HasConversion(new StronglyTypedIntId.EfCoreValueConverter());
        _ = modelBuilder
            .Entity<Entity<VogenIntId>>()
            .ToTable("VogenInt")
            .Property(e => e.Id)
            .HasConversion(new VogenIntId.EfCoreValueConverter());
        _ = modelBuilder
            .Entity<Entity<VogenNoValidationIntId>>()
            .ToTable("VogenNoValidationInt")
            .Property(e => e.Id)
            .HasConversion(new VogenNoValidationIntId.EfCoreValueConverter());
        _ = modelBuilder.Entity<Entity<Guid>>().ToTable("RawGuid");
        _ = modelBuilder.Entity<Entity<GuidId>>().ToTable("IdsGuid");
        _ = modelBuilder
            .Entity<Entity<StronglyTypedGuidId>>()
            .ToTable("StronglyTypedGuid")
            .Property(e => e.Id)
            .HasConversion(new StronglyTypedGuidId.EfCoreValueConverter());
        _ = modelBuilder
            .Entity<Entity<VogenGuidId>>()
            .ToTable("VogenGuid")
            .Property(e => e.Id)
            .HasConversion(new VogenGuidId.EfCoreValueConverter());
        _ = modelBuilder
            .Entity<Entity<VogenNoValidationGuidId>>()
            .ToTable("VogenNoValidationGuid")
            .Property(e => e.Id)
            .HasConversion(new VogenNoValidationGuidId.EfCoreValueConverter());
        _ = modelBuilder.Entity<Entity<string>>().ToTable("RawString");
        _ = modelBuilder.Entity<Entity<StringId>>().ToTable("IdsString");
        _ = modelBuilder
            .Entity<Entity<StronglyTypedStringId>>()
            .ToTable("StronglyTypedString")
            .Property(e => e.Id)
            .HasConversion(new StronglyTypedStringId.EfCoreValueConverter());
        _ = modelBuilder
            .Entity<Entity<VogenStringId>>()
            .ToTable("VogenString")
            .Property(e => e.Id)
            .HasConversion(new VogenStringId.EfCoreValueConverter());
        _ = modelBuilder
            .Entity<Entity<VogenNoValidationStringId>>()
            .ToTable("VogenNoValidationString")
            .Property(e => e.Id)
            .HasConversion(new VogenNoValidationStringId.EfCoreValueConverter());
    }
}
