namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

/// <summary>
/// Maps <see cref="int"/> and <see cref="long"/> ID keys that the database generates. One derived context per provider, because the
/// model is cached per context type and the sequence syntax differs.
/// </summary>
public abstract class KeyGenerationContext(DbContextOptions options) : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        _ = configurationBuilder.ConfigureNetEvolveIdsTestsIntegrationIds();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        MapHiLo<ProviderIntId>(modelBuilder);
        MapHiLo<ProviderLongId>(modelBuilder);
        MapSequence<ProviderIntId>(modelBuilder);
        MapSequence<ProviderLongId>(modelBuilder);
    }

    protected abstract PropertyBuilder<TId> UseHiLo<TId>(PropertyBuilder<TId> key);

    protected abstract PropertyBuilder<TId> UseSequenceDefault<TId>(
        ModelBuilder modelBuilder,
        PropertyBuilder<TId> key,
        string sequence
    );

    private void MapHiLo<TId>(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<HiLoKey<TId>>(e =>
        {
            _ = e.ToTable("HiLo" + typeof(TId).Name);
            _ = e.HasKey(p => p.Id);
            _ = UseHiLo(e.Property(p => p.Id));
        });

    private void MapSequence<TId>(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<SequenceKey<TId>>(e =>
        {
            _ = e.ToTable("Sequence" + typeof(TId).Name);
            _ = e.HasKey(p => p.Id);
            _ = UseSequenceDefault(modelBuilder, e.Property(p => p.Id), "Seq" + typeof(TId).Name);
        });
}
