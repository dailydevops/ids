namespace NetEvolve.Ids.Benchmarks;

// The hook returns its input, so the difference to IntId is the cost of the hook path alone.
[Id<int>]
internal readonly partial struct HookedIntId
{
    private static int NormalizeInput(int value) => value;
}
