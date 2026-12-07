namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class SqlServerKeyGenerationContext(DbContextOptions<SqlServerKeyGenerationContext> options)
    : KeyGenerationContext(options)
{
    protected override PropertyBuilder<TId> UseHiLo<TId>(PropertyBuilder<TId> key) =>
        SqlServerPropertyBuilderExtensions.UseHiLo(key);

    protected override PropertyBuilder<TId> UseSequenceDefault<TId>(
        ModelBuilder modelBuilder,
        PropertyBuilder<TId> key,
        string sequence
    )
    {
        _ = modelBuilder.HasSequence<long>(sequence);
        return key.HasDefaultValueSql($"NEXT VALUE FOR [{sequence}]");
    }
}
