namespace NetEvolve.Ids.Tests.Unit.Integration;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>
/// The emitted codec and copier and when they are emitted. Running them against the real Orleans packages is covered by the
/// integration tests.
/// </summary>
public class OrleansCodecTests
{
    // The file of the ID, and a declaration that only the section of the integration in that file contains.
    private const string HintSuffix = ".Id.g.cs";
    private const string Section = "class OrleansCodec";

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
    [Arguments("byte", "byte")]
    [Arguments("sbyte", "sbyte")]
    [Arguments("short", "short")]
    [Arguments("ushort", "ushort")]
    [Arguments("int", "int")]
    [Arguments("uint", "uint")]
    [Arguments("long", "long")]
    [Arguments("ulong", "ulong")]
    [Arguments("string", "string")]
    [Arguments("System.Guid", "global::System.Guid")]
    public async Task Codec_Backing_DelegatesToTheCodecOfTheRawType(
        string backing,
        string expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = Generate($"[Id<{backing}>] partial struct OrderId;", withOrleans: true, cancellationToken)
            .Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))
            .SourceText.ToString();

        _ = await Assert.That(text).Contains($"OrleansCodec(IFieldCodec<{expected}> raw)");
    }

    [Test]
    public async Task Codec_UserDeclaredNestedCodec_IsNotGeneratedAgain(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = Generate(
                "[Id<int>] partial struct OrderId { public sealed class OrleansCodec { } }",
                withOrleans: true,
                cancellationToken
            )
            .Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))
            .SourceText.ToString();

        _ = await Assert.That(text).DoesNotContain("class OrleansCodec");
        _ = await Assert.That(text).Contains("class OrleansCopier");
    }

    [Test]
    public async Task Codec_UserDeclaredNestedCopier_IsNotGeneratedAgain(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = Generate(
                "[Id<int>] partial struct OrderId { public sealed class OrleansCopier { } }",
                withOrleans: true,
                cancellationToken
            )
            .Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))
            .SourceText.ToString();

        _ = await Assert.That(text).DoesNotContain("class OrleansCopier");
        _ = await Assert.That(text).Contains("class OrleansCodec");
    }

    [Test]
    public async Task Codec_UserDeclaredCodecAndCopier_GeneratesNoNestedType(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = Generate(
                "[Id<int>] partial struct OrderId { public sealed class OrleansCodec { } public sealed class OrleansCopier { } }",
                withOrleans: true,
                cancellationToken
            )
            .Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))
            .SourceText.ToString();

        _ = await Assert.That(text).DoesNotContain("class OrleansCodec");
        _ = await Assert.That(text).DoesNotContain("class OrleansCopier");
        _ = await Assert.That(text).Contains("partial struct OrderId");
    }

    // The Orleans generator emits a codec for the type itself; a second one for the same type is ambiguous.
    [Test]
    public async Task Codec_UserAppliedGenerateSerializer_GeneratesNothing(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>, Orleans.GenerateSerializer] partial struct OrderId;",
            withOrleans: true,
            cancellationToken
        );

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
    }

    [Test]
    public async Task Codec_OrleansNotReferenced_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial struct OrderId;", withOrleans: false, cancellationToken);

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Codec_AutoGenerationDisabled_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] partial struct OrderId;",
            withOrleans: true,
            cancellationToken
        );

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Codec_InvalidDeclaration_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial class OrderId;", withOrleans: true, cancellationToken);

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
    }

    private static async Task Snapshot(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(declaration, withOrleans: true, cancellationToken);

        // Verify does not fail on missing content when the generator emits nothing, so guard explicitly.
        var generated = sources.Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal));
        _ = await Assert.That(generated.SourceText.ToString()).IsNotEmpty();
        _ = await Verify(generated.SourceText.ToString(), "cs");
    }

    private static List<GeneratedSourceResult> Generate(
        string source,
        bool withOrleans,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // The Ulid of the test host, so a Ulid ID is recognized as one. Orleans itself is a synthetic stand-in.
        var references = new List<MetadataReference>(OrleansReferences.Ulid());
        if (withOrleans)
        {
            references.Add(GeneratorHarness.CreateReference(OrleansReferences.Current, cancellationToken));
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
