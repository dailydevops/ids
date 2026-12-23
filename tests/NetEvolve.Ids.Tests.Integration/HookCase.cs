namespace NetEvolve.Ids.Tests.Integration;

/// <summary>One ID with a hook, read from a value the database may hold but the hook would change.</summary>
public abstract class HookCase(string name)
{
    public override string ToString() => name;

    /// <summary>The raw value the database read returns, without calling the hook.</summary>
    public abstract (string Stored, string Raw) DatabaseRead();

    /// <summary>The value each serializer and the type converter read for the stored value, which must be normalized.</summary>
    public abstract (string Reader, string Value)[] CheckedReads();

    /// <summary>The text of the normalized value.</summary>
    public abstract string Expected { get; }
}
