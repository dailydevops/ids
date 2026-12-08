namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;

/// <summary>One ID type that is serialized with MessagePack, next to its raw value.</summary>
public abstract class MessagePackCase(string name)
{
    public override string ToString() => name;

    /// <summary>
    /// The options with the factory of the generated formatters in front of the default chain of MessagePack. The source generator
    /// of MessagePack does not see the attribute of the generated formatter, so a type of this assembly is served by the factory only.
    /// </summary>
    public static MessagePackSerializerOptions Options() =>
        new(
            MessagePackFormatterFactory.Combine(
                IdMessagePackFormatterFactories.CreateNetEvolveIdsTestsIntegrationIdFormatterFactory(),
                MessagePackFormatterFactory.Default
            )
        );

    /// <summary>The bytes of the ID and of the raw value for the same shapes, as <c>(id, raw)</c> pairs of hexadecimal text.</summary>
    public abstract (string Id, string Raw)[] Compare(MessagePackSerializerOptions options);

    /// <summary>Whether the ID survives a round trip in every shape.</summary>
    public abstract bool RoundTrips(MessagePackSerializerOptions options);

    /// <summary>The bytes allocated per operation: <c>[id write, raw write, id read, raw read]</c>.</summary>
    public abstract long[] Allocations(MessagePackSerializerOptions options);
}
