namespace NetEvolve.Ids.Tests.Unit.Integration;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>
/// The emitted formatter and when it is emitted. Running it against the real MessagePack package is covered by the
/// integration tests: the package cannot be referenced by in-memory compilations of this project without CS1701.
/// </summary>
public class MessagePackFormatterTests
{
    // The file of the ID, and a declaration that only the section of the integration in that file contains.
    private const string HintSuffix = ".Id.g.cs";
    private const string Section = "[MessagePackFormatter(";

    [Test]
    public Task Snapshot_Int(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<int>] public partial struct OrderId; }", cancellationToken);

    [Test]
    public Task Snapshot_String(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<string>] public partial struct OrderId; }", cancellationToken);

    [Test]
    public Task Snapshot_Guid(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<System.Guid>] internal partial struct OrderId; }", cancellationToken);

    [Test]
    public Task Snapshot_Ulid(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<ByteAether.Ulid.Ulid>] public partial struct OrderId; }", cancellationToken);

    [Test]
    public Task Snapshot_Nested(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { public partial class Outer { [Id<long>] internal partial struct OrderId; } }",
            cancellationToken
        );

    [Test]
    [Arguments("byte", "ReadByte")]
    [Arguments("sbyte", "ReadSByte")]
    [Arguments("short", "ReadInt16")]
    [Arguments("ushort", "ReadUInt16")]
    [Arguments("int", "ReadInt32")]
    [Arguments("uint", "ReadUInt32")]
    [Arguments("long", "ReadInt64")]
    [Arguments("ulong", "ReadUInt64")]
    public async Task Formatter_Integer_UsesTheReaderOfTheRawType(
        string backing,
        string method,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = Generate($"[Id<{backing}>] partial struct OrderId;", withMessagePack: true, cancellationToken)
            .Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))
            .SourceText.ToString();

        _ = await Assert.That(text).Contains($"new OrderId(reader.{method}())");
        _ = await Assert.That(text).Contains("writer.Write(value.Value)");
        _ = await Assert.That(text).DoesNotContain("GetFormatterWithVerify");
    }

    [Test]
    public async Task Formatter_UserDeclaredNestedType_KeepsOnlyTheAttribute(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = Generate(
                "[Id<int>] partial struct OrderId { public sealed class MessagePackFormatter { } }",
                withMessagePack: true,
                cancellationToken
            )
            .Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))
            .SourceText.ToString();

        _ = await Assert.That(text).Contains("[MessagePackFormatter(typeof(OrderId.MessagePackFormatter))]");
        _ = await Assert.That(text).DoesNotContain("sealed class MessagePackFormatter");
    }

    // A second attribute would be CS0579, and a second formatter for the type is MsgPack009 of the MessagePack analyzer.
    [Test]
    public async Task Formatter_UserAppliedAttribute_GeneratesNothing(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>, MessagePack.MessagePackFormatter(typeof(OrderId))] partial struct OrderId;",
            withMessagePack: true,
            cancellationToken
        );

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
    }

    [Test]
    public async Task Formatter_MessagePackNotReferenced_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial struct OrderId;", withMessagePack: false, cancellationToken);

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Formatter_AutoGenerationDisabled_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] partial struct OrderId;",
            withMessagePack: true,
            cancellationToken
        );

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Formatter_InvalidDeclaration_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial class OrderId;", withMessagePack: true, cancellationToken);

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
    }

    private static async Task Snapshot(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(declaration, withMessagePack: true, cancellationToken);

        // Verify does not fail on missing content when the generator emits nothing, so guard explicitly.
        var generated = sources.Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal));
        _ = await Assert.That(generated.SourceText.ToString()).IsNotEmpty();
        _ = await Verify(generated.SourceText.ToString(), "cs");
    }

    private static List<GeneratedSourceResult> Generate(
        string source,
        bool withMessagePack,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // The Ulid of the test host, so a Ulid ID is recognized as one. MessagePack itself is a synthetic stand-in.
        var references = new List<MetadataReference>(MessagePackReferences.Ulid());
        if (withMessagePack)
        {
            references.Add(GeneratorHarness.CreateReference(MessagePackReferences.Current, cancellationToken));
        }

        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + source,
            references,
            cancellationToken
        );
        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        return
        [
            .. driver
                .GetRunResult()
                .Results.Single()
                .GeneratedSources.Where(s => s.HintName != MarkerAttributes.HintName),
        ];
    }
}
