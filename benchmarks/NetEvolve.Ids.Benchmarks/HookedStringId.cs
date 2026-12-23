namespace NetEvolve.Ids.Benchmarks;

// The hook returns its input, so the difference to StringId is the cost of the hook path alone.
[Id<string>]
internal readonly partial struct HookedStringId
{
    private static string NormalizeInput(string value) => value;
}
