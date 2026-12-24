namespace NetEvolve.Ids.Tests.Unit.Integration;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>
/// The converters of an ID with <c>Validate</c> read through <c>TryCreate</c>, so they can throw the exception of their
/// library. What they throw at run time is covered by the integration tests.
/// </summary>
public class ValidatedIdSerializerTests
{
    private const string Ids = """
        [Id<int>] public partial struct IntId { static string? Validate(int value) => null; }
        [Id<string>] public partial struct StringId { static string? Validate(string value) => null; }
        [Id<System.Guid>] public partial struct GuidId { static string? Validate(System.Guid value) => null; }
        [Id<ByteAether.Ulid.Ulid>] public partial struct UlidId { static string? Validate(ByteAether.Ulid.Ulid value) => null; }
        """;

    [Test]
    [Arguments(3)]
    [Arguments(4)]
    public async Task LocalIds_ReadThroughTryCreate(int messagePack, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "using NetEvolve.Ids;\n[assembly: IdSupportNewtonsoftJson]\n[assembly: IdSupportTypeConverter]\n" + Ids,
            [
                .. MessagePackReferences.Ulid(),
                .. messagePack == 3 ? MessagePackReferences.RealV3() : MessagePackReferences.RealV4(),
                .. NewtonsoftJson(),
            ],
            cancellationToken
        );

        _ = await Assert.That(sources).Contains("throw new global::System.FormatException(error!)");
        _ = await Assert.That(sources).Contains("JsonSerializationException(error!)");
        _ = await Assert.That(sources).Contains("MessagePackSerializationException(error!)");
        _ = await Assert.That(sources).Contains("JsonException(error!)");
    }

    [Test]
    [Arguments(3)]
    [Arguments(4)]
    public async Task ForeignIds_ReadThroughTryCreate(int messagePack, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "DomainAssembly",
            "#nullable enable\nusing NetEvolve.Ids;\nnamespace Domain {\n" + Ids + "\n}",
            MessagePackReferences.Ulid(),
            cancellationToken
        );

        var sources = Generate(
            "using NetEvolve.Ids;\n[assembly: IdSupportMessagePack<Domain.IntId>]\n[assembly: IdSupportMessagePack<Domain.StringId>]",
            [
                MetadataReference.CreateFromImage(domain),
                .. MessagePackReferences.Ulid(),
                .. messagePack == 3 ? MessagePackReferences.RealV3() : MessagePackReferences.RealV4(),
            ],
            cancellationToken
        );

        _ = await Assert.That(sources).Contains("global::Domain.IntId.TryCreate(value, out var id, out var error)");
    }

    // The base class of the generated TypeConverter names Uri.
    private static IEnumerable<MetadataReference> NewtonsoftJson() =>
        [
            GeneratorHarness.CreateFileReference(typeof(Newtonsoft.Json.JsonConverter).Assembly.Location),
            GeneratorHarness.CreateFileReference(typeof(Uri).Assembly.Location),
            GeneratorHarness.CreateFileReference(typeof(System.Text.Json.JsonSerializer).Assembly.Location),
            GeneratorHarness.CreateFileReference(typeof(System.ComponentModel.TypeConverter).Assembly.Location),
            GeneratorHarness.CreateFileReference(
                typeof(System.ComponentModel.TypeConverterAttribute).Assembly.Location
            ),
        ];

    // Compiles the generated code too: GeneratorHarness.Load emits it.
    private static string Generate(string source, MetadataReference[] references, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation("Consumer", source, references, cancellationToken);
        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        _ = GeneratorHarness.Load(updated);

        return string.Concat(
            driver.GetRunResult().Results.Single().GeneratedSources.Select(s => s.SourceText.ToString())
        );
    }
}
