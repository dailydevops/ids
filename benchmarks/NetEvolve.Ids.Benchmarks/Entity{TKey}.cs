namespace NetEvolve.Ids.Benchmarks;

/// <summary>A row keyed by either a raw value or an ID.</summary>
internal sealed class Entity<TKey>
{
    public TKey Id { get; set; } = default!;
}
