namespace NetEvolve.Ids.Tests.Integration;

/// <summary>One ID type that is serialized with Newtonsoft.Json, next to its raw value.</summary>
public abstract class NewtonsoftJsonCase(string name)
{
    public override string ToString() => name;

    /// <summary>The JSON of the ID and of the raw value for the same shapes, as <c>(id, raw)</c> pairs.</summary>
    public abstract (string Id, string Raw)[] Compare();

    /// <summary>Whether the ID survives a round trip in every shape.</summary>
    public abstract bool RoundTrips();

    /// <summary>Whether a JSON null is refused for a non-nullable ID (top level, property and element) and kept as null for a nullable one.</summary>
    public abstract bool HandlesNull();

    public abstract bool DictionaryKeyRoundTrips();
}
