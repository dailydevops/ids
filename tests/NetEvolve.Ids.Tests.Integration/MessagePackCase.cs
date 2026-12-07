namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;
using MessagePack.Resolvers;

/// <summary>One ID type that is serialized with MessagePack, next to its raw value.</summary>
public abstract class MessagePackCase(string name)
{
    public override string ToString() => name;

    /// <summary>
    /// The options of one of the two ways to use the generated formatters. The attribute path is the standard resolver, which finds
    /// the formatter through the attribute of the ID. The registration path starts from a resolver that looks up no attribute and no
    /// nested type, so the formatters can only come from the generated <c>Add{Assembly}IdFormatters</c>.
    /// </summary>
    public static MessagePackSerializerOptions Options(bool registered) =>
        registered
            ? MessagePackSerializerOptions
                .Standard.WithResolver(
                    CompositeResolver.Create(
                        BuiltinResolver.Instance,
                        DynamicGenericResolver.Instance,
                        DynamicObjectResolver.Instance
                    )
                )
                .AddNetEvolveIdsTestsIntegrationIdFormatters()
            : MessagePackSerializerOptions.Standard;

    /// <summary>The bytes of the ID and of the raw value for the same shapes, as <c>(id, raw)</c> pairs of hexadecimal text.</summary>
    public abstract (string Id, string Raw)[] Compare(MessagePackSerializerOptions options);

    /// <summary>Whether the ID survives a round trip in every shape.</summary>
    public abstract bool RoundTrips(MessagePackSerializerOptions options);

    /// <summary>The bytes allocated per operation: <c>[id write, raw write, id read, raw read]</c>.</summary>
    public abstract long[] Allocations(MessagePackSerializerOptions options);
}
