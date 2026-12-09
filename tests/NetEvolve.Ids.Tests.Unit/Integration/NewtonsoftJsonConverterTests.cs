namespace NetEvolve.Ids.Tests.Unit.Integration;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>
/// The emitted Newtonsoft.Json converter and when it is emitted. Running it against the real library is covered by the
/// integration tests.
/// </summary>
public class NewtonsoftJsonConverterTests
{
    private const string HintSuffix = ".NewtonsoftJson.g.cs";

    // The generator detects the type JsonConverter in the assembly Newtonsoft.Json; the attribute lets a test apply its own.
    private const string Reference = """
        namespace Newtonsoft.Json
        {
            public abstract class JsonConverter { }

            [System.AttributeUsage(System.AttributeTargets.All)]
            public sealed class JsonConverterAttribute(System.Type converterType) : System.Attribute { }
        }
        """;

    [Test]
    public Task Snapshot_Int(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { [Id<int>, IdSupportNewtonsoftJson] public partial struct OrderId; }",
            cancellationToken
        );

    [Test]
    public Task Snapshot_String(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { [Id<string>, IdSupportNewtonsoftJson] public partial struct OrderId; }",
            cancellationToken
        );

    [Test]
    public Task Snapshot_Guid(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { [Id<System.Guid>, IdSupportNewtonsoftJson] internal partial struct OrderId; }",
            cancellationToken
        );

    [Test]
    public Task Snapshot_Ulid(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { [Id<ByteAether.Ulid.Ulid>, IdSupportNewtonsoftJson] public partial struct OrderId; }",
            cancellationToken
        );

    [Test]
    public Task Snapshot_Nested(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { public partial class Outer { [Id<long>, IdSupportNewtonsoftJson] internal partial struct OrderId; } }",
            cancellationToken
        );

    [Test]
    public async Task Converter_ReferencedWithoutOptIn_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial struct OrderId;", withNewtonsoft: true, cancellationToken);

        _ = await Assert.That(sources.Where(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))).IsEmpty();
        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    [Arguments("[assembly: IdSupportNewtonsoftJson]\n[Id<int>] partial struct OrderId;")]
    [Arguments("[Id<int>, IdSupportNewtonsoftJson] partial struct OrderId;")]
    [Arguments(
        "[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportNewtonsoftJson]\n[Id<int>] partial struct OrderId;"
    )]
    public async Task Converter_OptedIn_IsGenerated(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(source, withNewtonsoft: true, cancellationToken);

        _ = await Assert
            .That(sources.Count(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal)))
            .IsEqualTo(1);
    }

    [Test]
    public async Task Converter_NewtonsoftNotReferenced_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>, IdSupportNewtonsoftJson] partial struct OrderId;",
            withNewtonsoft: false,
            cancellationToken
        );

        _ = await Assert.That(sources.Where(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))).IsEmpty();
    }

    [Test]
    public async Task Converter_InvalidDeclaration_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>, IdSupportNewtonsoftJson] partial class OrderId;",
            withNewtonsoft: true,
            cancellationToken
        );

        _ = await Assert.That(sources.Where(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))).IsEmpty();
    }

    // A converter attribute the user applied wins; a second one would be CS0579.
    [Test]
    public async Task Converter_UserAppliedAttribute_IsNotAppliedTwice(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>, IdSupportNewtonsoftJson, Newtonsoft.Json.JsonConverter(typeof(object))] partial struct OrderId;",
            withNewtonsoft: true,
            cancellationToken
        );

        var generated = sources.Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal));
        _ = await Assert.That(generated.SourceText.ToString()).DoesNotContain("JsonConverterAttribute");
        _ = await Assert.That(generated.SourceText.ToString()).Contains("NewtonsoftJsonConverter");
    }

    // A nested type of the same name declared by the user wins; the attribute then refers to it.
    [Test]
    public async Task Converter_UserDeclaredNestedType_IsNotGeneratedAgain(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>, IdSupportNewtonsoftJson] partial struct OrderId { public sealed class NewtonsoftJsonConverter : Newtonsoft.Json.JsonConverter { } }",
            withNewtonsoft: true,
            cancellationToken
        );

        var generated = sources.Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal));
        _ = await Assert.That(generated.SourceText.ToString()).Contains("typeof(OrderId.NewtonsoftJsonConverter)");
        _ = await Assert.That(generated.SourceText.ToString()).DoesNotContain("sealed class");
    }

    private static async Task Snapshot(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(declaration, withNewtonsoft: true, cancellationToken);

        // Verify does not fail on missing content when the generator emits nothing, so guard explicitly.
        var generated = sources.Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal));
        _ = await Assert.That(generated.SourceText.ToString()).IsNotEmpty();
        _ = await Verify(generated.SourceText.ToString(), "cs");
    }

    private static List<GeneratedSourceResult> Generate(
        string source,
        bool withNewtonsoft,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // The Ulid of the test host, so a Ulid ID is recognized as one. Newtonsoft.Json itself is a synthetic stand-in.
        var references = new List<MetadataReference>(MessagePackReferences.Ulid());
        if (withNewtonsoft)
        {
            references.Add(GeneratorHarness.CreateReference(Reference, cancellationToken));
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
