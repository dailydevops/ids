namespace NetEvolve.Ids.Tests.Unit.Integration;

using Microsoft.CodeAnalysis;

/// <summary>
/// References for the Orleans tests. Orleans itself is a synthetic stand-in: the generator only detects
/// <c>Orleans.Serialization.Codecs.IFieldCodec&lt;T&gt;</c> in the assembly <c>Orleans.Serialization</c> and the
/// <c>GenerateSerializerAttribute</c> a user applied. The emitted code runs against the real packages in the integration tests.
/// </summary>
internal static class OrleansReferences
{
    // The attribute is in Orleans.Serialization.Abstractions in the real package; one assembly named Orleans.Serialization is enough here.
    internal const string Current = """
        namespace Orleans.Serialization.Codecs { public interface IFieldCodec<T> { } }
        namespace Orleans
        {
            [System.AttributeUsage(System.AttributeTargets.All)]
            public sealed class GenerateSerializerAttribute : System.Attribute { }
        }
        """;

    /// <summary>The real <c>ByteAether.Ulid</c>.</summary>
    internal static IEnumerable<MetadataReference> Ulid() => MessagePackReferences.Ulid();
}
