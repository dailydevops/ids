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
    // The file of the ID, and a declaration that only the section of the integration in that file contains.
    private const string HintSuffix = ".Id.g.cs";
    private const string Section = "class NewtonsoftJsonConverter";

    // The generator detects the type JsonConverter in the assembly Newtonsoft.Json; the attribute lets a test apply its own.
    internal const string Reference = """
        namespace Newtonsoft.Json
        {
            public abstract class JsonConverter { }

            [System.AttributeUsage(System.AttributeTargets.All)]
            public sealed class JsonConverterAttribute : System.Attribute { public JsonConverterAttribute(System.Type converterType) { } }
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

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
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
            .That(sources.Count(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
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

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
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

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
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

    // Both libraries declare JsonConverter and JsonException (CS0104). The file of an ID with both writes their types fully
    // qualified instead of importing their namespaces, also in the global namespace, where no namespace block scopes them.
    [Test]
    [Arguments("namespace Shop { [Id<int>, IdSupportNewtonsoftJson] public partial struct OrderId; }")]
    [Arguments("[Id<int>, IdSupportNewtonsoftJson] public partial struct OrderId;")]
    public async Task Converter_WithSystemTextJson_QualifiesBothLibrariesAndCompiles(
        string source,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (text, errors) = Compile(source, withNewtonsoft: true, withSystemTextJson: true, cancellationToken);

        _ = await Assert.That(errors).IsEmpty();
        _ = await Assert
            .That(text)
            .Contains("[global::Newtonsoft.Json.JsonConverter(typeof(OrderId.NewtonsoftJsonConverter))]");
        _ = await Assert
            .That(text)
            .Contains(
                "[global::System.Text.Json.Serialization.JsonConverter(typeof(OrderId.SystemTextJsonConverter))]"
            );
        _ = await Assert.That(text).DoesNotContain("using Newtonsoft.Json;");
        _ = await Assert.That(text).DoesNotContain("using System.Text.Json");
    }

    [Test]
    [Arguments(
        "[Id<int>, IdSupportNewtonsoftJson] public partial struct OrderId;",
        true,
        false,
        "using Newtonsoft.Json;"
    )]
    [Arguments("[Id<int>] public partial struct OrderId;", false, true, "using System.Text.Json;")]
    public async Task Converter_OneJsonLibrary_KeepsTheUsingDirectives(
        string source,
        bool withNewtonsoft,
        bool withSystemTextJson,
        string directive,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (text, errors) = Compile(source, withNewtonsoft, withSystemTextJson, cancellationToken);

        _ = await Assert.That(errors).IsEmpty();
        _ = await Assert.That(text).Contains(directive);
        _ = await Assert.That(text).DoesNotContain("global::Newtonsoft.Json.");
        _ = await Assert.That(text).DoesNotContain("global::System.Text.Json.");
    }

    // The members of Newtonsoft.Json that the generated converter uses, and its JsonException, so the generated code compiles.
    private const string CompilingReference = """
        namespace Newtonsoft.Json
        {
            public enum JsonToken { None, Null }

            public abstract class JsonReader { public JsonToken TokenType => JsonToken.None; }

            public abstract class JsonWriter
            {
                public void WriteValue(object? value) { }

                public void WriteNull() { }
            }

            public sealed class JsonSerializer { public T? Deserialize<T>(JsonReader reader) => default; }

            public class JsonException : System.Exception { public JsonException(string message) : base(message) { } }

            public sealed class JsonSerializationException : JsonException { public JsonSerializationException(string message) : base(message) { } }

            public abstract class JsonConverter {
                public abstract bool CanConvert(System.Type objectType);

                public abstract void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer);

                public abstract object? ReadJson(JsonReader reader, System.Type objectType, object? existingValue, JsonSerializer serializer);
            }

            [System.AttributeUsage(System.AttributeTargets.All)]
            public sealed class JsonConverterAttribute : System.Attribute
            {
                public JsonConverterAttribute(System.Type converterType) { }
            }
        }
        """;

    private static (string Text, List<Diagnostic> Errors) Compile(
        string source,
        bool withNewtonsoft,
        bool withSystemTextJson,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var references = new List<MetadataReference>();
        if (withNewtonsoft)
        {
            references.Add(GeneratorHarness.CreateReference(CompilingReference, cancellationToken));
        }

        if (withSystemTextJson)
        {
            references.AddRange(SystemTextJsonConverterTests.JsonReferences());
        }

        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + source,
            references,
            cancellationToken
        );
        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        var text = driver
            .GetRunResult()
            .Results.Single()
            .GeneratedSources.Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))
            .SourceText.ToString();
        return (
            text,
            [.. updated.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error)]
        );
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
