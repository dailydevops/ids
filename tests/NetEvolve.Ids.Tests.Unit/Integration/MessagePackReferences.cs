namespace NetEvolve.Ids.Tests.Unit.Integration;

using System.Reflection;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;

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
            public sealed class MessagePackFormatterAttribute : System.Attribute { public MessagePackFormatterAttribute(System.Type formatterType) { } }
        }
        """;

    /// <summary>
    /// The stand-in for MessagePack 4, where the interface moved to the namespace <c>MessagePack</c> and takes the buffers as
    /// type arguments. Like the other one it only needs what the generator detects.
    /// </summary>
    internal const string V4 = """
        namespace MessagePack
        {
            public interface IMessagePackFormatter<TWriteBuffer, TReadBuffer, T> { }

            [System.AttributeUsage(System.AttributeTargets.All, AllowMultiple = true)]
            public sealed class MessagePackFormatterAttribute : System.Attribute { public MessagePackFormatterAttribute(System.Type formatterType) { } }
        }
        """;

    /// <summary>The real assemblies of MessagePack 4 (the version pinned centrally) and SerializerFoundation.</summary>
    internal static IEnumerable<MetadataReference> RealV4() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path =>
                Path.GetFileName(path) is "MessagePack.dll" or "SerializerFoundation.dll" or "System.Memory.dll"
            )
            .Select(path => GeneratorHarness.CreateFileReference(path));

    /// <summary>
    /// The real assemblies of MessagePack 3, restored next to the 4 without being referenced by the project, which cannot
    /// reference two versions of one package.
    /// </summary>
    internal static IEnumerable<MetadataReference> RealV3() =>
        typeof(MessagePackReferences)
            .Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "MessagePackV3Assemblies")
            .Value!.Split(';')
            .Concat(
                // The assemblies of version 3 are built for netstandard2.0 and name its facades.
                ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                    .Split(Path.PathSeparator)
                    .Where(path => Path.GetFileName(path) is "netstandard.dll" or "System.Memory.dll")
            )
            .Select(path => GeneratorHarness.CreateFileReference(path));

    /// <summary>The real <c>ByteAether.Ulid</c>.</summary>
    internal static IEnumerable<MetadataReference> Ulid() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path) == "ByteAether.Ulid.dll")
            .Select(path => GeneratorHarness.CreateFileReference(path));
}
