namespace NetEvolve.Ids.Tests.Integration;

/// <summary>One ID type that is serialized with Orleans, next to its raw value.</summary>
public abstract class OrleansCase(string name)
{
    public override string ToString() => name;

    /// <summary>The bytes of the ID and of the raw value for the same shapes, as <c>(id, raw)</c> pairs of hexadecimal text.</summary>
    public abstract (string Id, string Raw)[] Compare(IServiceProvider services);

    /// <summary>Whether the ID survives a round trip in every shape.</summary>
    public abstract bool RoundTrips(IServiceProvider services);

    /// <summary>Whether the copier returns equal values in every shape.</summary>
    public abstract bool Copies(IServiceProvider services);
}
