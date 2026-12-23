namespace NetEvolve.Ids.Tests.Integration;

/// <summary>One ID with a <c>Validate</c> method and a value it rejects, read through every integration.</summary>
public abstract class ValidationCase(string name)
{
    public override string ToString() => name;

    /// <summary>The reads that must fail with the exception of their library, and what each of them threw.</summary>
    public abstract (string Reader, Type Expected, Exception? Thrown)[] CheckedReads();

    /// <summary>
    /// The pre-set instance, which <c>Validate</c> rejects, and what every checked read and the database read return for
    /// its serialized form.
    /// </summary>
    public abstract (string Reader, string Expected, string Read)[] PresetRoundTrips();

    /// <summary>The text of the value a database read returns, and the one of the stored value.</summary>
    public abstract (string Read, string Stored) DatabaseRead();
}
