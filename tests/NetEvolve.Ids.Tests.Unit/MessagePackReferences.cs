namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis;

/// <summary>
/// References for the MessagePack tests. MessagePack itself is a synthetic stand-in: the generator only detects
/// <c>MessagePack.Formatters.IMessagePackFormatter&lt;T&gt;</c> in the assembly <c>MessagePack</c> and the
/// <c>MessagePackFormatterAttribute</c> a user applied. The real package cannot be
/// referenced by in-memory compilations here (its System.Memory reference reports CS1701 against the one of the test host),
/// so the emitted code runs against it in the integration tests.
/// </summary>
internal static class MessagePackReferences
{
    // The attribute is in MessagePack.Annotations in the real package; one assembly named MessagePack is enough for the tests.
    internal const string Current = """
        namespace MessagePack.Formatters { public interface IMessagePackFormatter<T> { } }
        namespace MessagePack
        {
            [System.AttributeUsage(System.AttributeTargets.All, AllowMultiple = true)]
            public sealed class MessagePackFormatterAttribute(System.Type formatterType) : System.Attribute { }
        }
        """;

    /// <summary>The real <c>ByteAether.Ulid</c>.</summary>
    internal static IEnumerable<MetadataReference> Ulid() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path) == "ByteAether.Ulid.dll")
            .Select(path => GeneratorHarness.CreateFileReference(path));
}
