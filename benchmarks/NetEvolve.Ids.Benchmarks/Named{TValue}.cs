namespace NetEvolve.Ids.Benchmarks;

/// <summary>A row with an int key and one property of the type under test.</summary>
internal sealed class Named<TValue>
{
    public int Id { get; set; }
    public TValue Value { get; set; } = default!;
}
