namespace NetEvolve.Ids.Benchmarks;

/// <summary>Two arrays of equal but distinct values, a dictionary of the first and the second in a fixed shuffled order.</summary>
internal sealed class ComparisonData<T>
    where T : notnull
{
    public ComparisonData(Func<int, T> create)
    {
        A = [.. Enumerable.Range(0, ComparisonValues.Count).Select(create)];
        B = [.. Enumerable.Range(0, ComparisonValues.Count).Select(create)];
        Results = new T[ComparisonValues.Count];
        Table = [];
        for (var i = 0; i < A.Length; i++)
        {
            Table.Add(A[i], i);
        }

        // Fisher-Yates with a fixed xorshift sequence, so every run looks up the keys in the same order.
        var order = Enumerable.Range(0, A.Length).ToArray();
        var state = 2_463_534_242u;
        for (var i = order.Length - 1; i > 0; i--)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            var j = (int)(state % (uint)(i + 1));
            (order[i], order[j]) = (order[j], order[i]);
        }

        Shuffled = [.. order.Select(i => B[i])];
    }

    public T[] A { get; }

    public T[] B { get; }

    public T[] Results { get; }

    public T[] Shuffled { get; }

    public Dictionary<T, int> Table { get; }
}
