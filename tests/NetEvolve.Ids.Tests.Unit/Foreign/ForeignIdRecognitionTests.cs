namespace NetEvolve.Ids.Tests.Unit.Foreign;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Builders;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Foreign;
using NetEvolve.Ids.Integration;
using NetEvolve.Ids.Tests.Unit.Generator;
using NetEvolve.Ids.Tests.Unit.Integration;

/// <summary>
/// Which types of a referenced assembly count as generated IDs: the attribute of their own assembly and the public shape of the
/// generated code, read from compiled metadata like a build does.
/// </summary>
public class ForeignIdRecognitionTests
{
    [Test]
    [Arguments("[Id<int>] public partial struct Good;", "Good", true)]
    [Arguments("[Id<System.Guid>] public partial struct Good;", "Good", true)]
    [Arguments("[Id<string>] public partial struct Good;", "Good", true)]
    [Arguments("public class Good;", "Good", false)]
    [Arguments("public struct Good;", "Good", false)]
    [Arguments("[Id<int>] public partial struct Good<T>;", "Good`1", false)]
    [Arguments("[Id<int>] public partial record struct Good;", "Good", false)]
    [Arguments("[Id<decimal>] public partial struct Good;", "Good", false)]
    [Arguments("[Id<int>] public struct Good;", "Good", false)]
    [Arguments("[Id<int>] internal partial struct Good;", "Good", false)]
    [Arguments("public partial class Outer<T> { [Id<int>] public partial struct Good; }", "Outer`1+Good", false)]
    [Arguments("public partial class Outer { [Id<int>] public partial struct Good; }", "Outer+Good", true)]
    public async Task Create_RecognizesTheGeneratedShapeOnly(
        string declaration,
        string metadataName,
        bool expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var model = Recognize($"using NetEvolve.Ids;\n{declaration}", metadataName, [], "Infra", cancellationToken);

        _ = await Assert.That(model is not null).IsEqualTo(expected);
    }

    [Test]
    public async Task Create_NestedId_KeepsTheContainingTypesAndNamesItsHolderByTheWholePath(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var model = Recognize(
            "using NetEvolve.Ids;\nnamespace Domain { public partial class Outer { [Id<long>] public partial struct OrderId; } }",
            "Domain.Outer+OrderId",
            [],
            "Infra",
            cancellationToken
        )!;

        _ = await Assert.That(model.ContainingTypes.AsImmutableArray().Select(t => t.Name)).IsEquivalentTo(["Outer"]);
        _ = await Assert.That(model.IsForeign).IsTrue();
        _ = await Assert.That(model.BackingType).IsEqualTo("long");
        _ = await Assert.That(GeneratedSource.GetTypeName(model)).IsEqualTo("global::Domain.Outer.OrderId");
        _ = await Assert
            .That(GeneratedSource.GetOwnerName(model, Integrations.Dapper))
            .IsEqualTo("global::NetEvolve.Ids.ForeignIds.Domain_Outer_OrderId");
    }

    [Test]
    public async Task Create_NamesWithUnderscores_GetDistinctHolders(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = Recognize(
            "using NetEvolve.Ids;\nnamespace A.B_C { [Id<int>] public partial struct X; }",
            "A.B_C.X",
            [],
            "Infra",
            cancellationToken
        )!;
        var second = Recognize(
            "using NetEvolve.Ids;\nnamespace A_B.C { [Id<int>] public partial struct X; }",
            "A_B.C.X",
            [],
            "Infra",
            cancellationToken
        )!;

        _ = await Assert
            .That(GeneratedSource.GetOwnerName(first, Integrations.Dapper))
            .IsNotEqualTo(GeneratedSource.GetOwnerName(second, Integrations.Dapper));
    }

    [Test]
    public async Task Create_UlidId_IsRecognizedWithItsBackingType(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var model = Recognize(
            "using NetEvolve.Ids;\n[Id<ByteAether.Ulid.Ulid>] public partial struct Good;",
            "Good",
            [.. MessagePackReferences.Ulid()],
            "Infra",
            cancellationToken
        )!;

        _ = await Assert.That(model.BackingIsUlid).IsTrue();
        _ = await Assert.That(model.BackingType).IsEqualTo("global::ByteAether.Ulid.Ulid");
    }

    [Test]
    public async Task Create_InternalId_IsRecognizedOnlyForAFriendAssembly(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        const string Source =
            "using NetEvolve.Ids;\n[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"Friend\")]\n[Id<int>] internal partial struct Good;";

        var friend = Recognize(Source, "Good", [], "Friend", cancellationToken);
        var stranger = Recognize(Source, "Good", [], "Stranger", cancellationToken);

        _ = await Assert.That(friend?.Accessibility).IsEqualTo(Accessibility.Internal);
        _ = await Assert.That(stranger).IsNull();
    }

    [Test]
    public async Task Create_UsesTheNestedTypesOfTheDeclaringAssemblyAndKeepsTheConvertersOfTheUser(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        MetadataReference[] stubs =
        {
            GeneratorHarness.CreateReference(MessagePackReferences.Current, cancellationToken),
            GeneratorHarness.CreateReference(OrleansReferences.Current, cancellationToken),
            GeneratorHarness.CreateFileReference(typeof(System.Text.Json.JsonSerializer).Assembly.Location),
        };
        const string Source = """
            using NetEvolve.Ids;
            using System.Text.Json;
            using System.Text.Json.Serialization;

            // Only the System.Text.Json converter is generated; the stubs of the other libraries only stand in for their attributes.
            [assembly: IdAutoGeneration(false)]
            [assembly: IdSupportSystemTextJson]

            // The generator adds its own nested converter and the attribute that names it.
            [Id<int>] public partial struct Generated;

            // The converter of the user wins over the generated one.
            [Id<int>, JsonConverter(typeof(OwnConverter))] public partial struct OwnJson;

            public sealed class OwnConverter : JsonConverter<OwnJson>
            {
                public override OwnJson Read(ref Utf8JsonReader reader, System.Type typeToConvert, JsonSerializerOptions options) => default;
                public override void Write(Utf8JsonWriter writer, OwnJson value, JsonSerializerOptions options) { }
            }

            // The formatter of the user: once a nested type, once a type elsewhere.
            [Id<int>, MessagePack.MessagePackFormatter(typeof(NestedFormatter.MessagePackFormatter))]
            public partial struct NestedFormatter
            {
                public sealed class MessagePackFormatter : MessagePack.Formatters.IMessagePackFormatter<NestedFormatter> { }
            }

            [Id<int>, MessagePack.MessagePackFormatter(typeof(OtherFormatter))]
            public partial struct OwnFormatter;

            public sealed class OtherFormatter { }

            [Id<int>, Orleans.GenerateSerializer] public partial struct OwnOrleans;
            """;
        var domain = GeneratorHarness.EmitDomain(
            "Domain" + Guid.NewGuid().ToString("N"),
            Source,
            stubs,
            cancellationToken
        );
        var compilation = GeneratorHarness.CreateCompilation(
            "Infra",
            string.Empty,
            [.. stubs, MetadataReference.CreateFromImage(domain)],
            cancellationToken
        );
        IdDeclaration Create(string name) =>
            ForeignIdFactory.Create(compilation, compilation.GetTypeByMetadataName(name)!)!;

        var generated = Create("Generated");
        var ownJson = Create("OwnJson");
        var nestedFormatter = Create("NestedFormatter");
        var ownFormatter = Create("OwnFormatter");
        var ownOrleans = Create("OwnOrleans");

        _ = await Assert.That(generated.HasJsonConverterAttribute).IsFalse();
        _ = await Assert.That(generated.ReusedIntegrations.HasFlag(Integrations.SystemTextJson)).IsTrue();
        _ = await Assert.That(ownJson.HasJsonConverterAttribute).IsTrue();
        _ = await Assert.That(nestedFormatter.HasMessagePackFormatterAttribute).IsFalse();
        _ = await Assert.That(nestedFormatter.ReusedIntegrations.HasFlag(Integrations.MessagePack)).IsTrue();
        _ = await Assert.That(ownFormatter.HasMessagePackFormatterAttribute).IsTrue();
        _ = await Assert.That(ownFormatter.ReusedIntegrations.HasFlag(Integrations.MessagePack)).IsFalse();
        _ = await Assert.That(ownOrleans.HasOrleansSerializerAttribute).IsTrue();
        // Nothing of the other integrations exists in the declaring assembly.
        _ = await Assert.That(generated.ReusedIntegrations.HasFlag(Integrations.EntityFramework)).IsFalse();
    }

    [Test]
    public async Task Request_ForAnUnresolvedType_IsLeftToTheCompiler(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Infra",
            "using NetEvolve.Ids;\n[assembly: IdSupportEntityFramework<Missing.OrderId>]",
            GeneratorHarness.EfCoreReferences(),
            cancellationToken
        );

        var result = GeneratorHarness.Run(compilation, cancellationToken).Driver.GetRunResult();

        _ = await Assert
            .That(result.Diagnostics.Where(d => d.Id.StartsWith("NEID", StringComparison.Ordinal)))
            .IsEmpty();
        _ = await Assert.That(ForeignIdFactory.Collect(compilation, cancellationToken).AsImmutableArray()).IsEmpty();
    }

    // A type that carries the attribute but is written by hand: every member the generated code of this assembly uses must exist.
    [Test]
    [Arguments("", "", true)]
    [Arguments("public Good(int value)", "internal Good(int value)", false)]
    [Arguments("public Good(int value)", "public Good(long value)", false)]
    [Arguments("public Good(int value)", "public Good(int value, int other)", false)]
    [Arguments("public int Value { get; }", "internal int Value { get; }", false)]
    [Arguments("public int Value { get; }", "public int Value { internal get; set; }", false)]
    [Arguments("public int Value { get; }", "public int Value { set { } }", false)]
    [Arguments("public int Value { get; }", "public static int Value { get; }", false)]
    [Arguments("public int Value { get; }", "public long Value { get; }", false)]
    [Arguments("public int Value { get; }", "public int Value;", false)]
    [Arguments("explicit operator int(Good id)", "explicit operator long(Good id)", false)]
    [Arguments("explicit operator Good(int value)", "explicit operator Good(long value)", false)]
    public async Task Create_HandWrittenType_NeedsTheWholeShape(
        string member,
        string replacement,
        bool expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(member);
        var source = HandWritten("");
        if (member.Length > 0)
        {
            source = source.Replace(member, replacement, StringComparison.Ordinal);
        }

        var model = Recognize(source, "Good", [], "Infra", cancellationToken);

        _ = await Assert.That(model is not null).IsEqualTo(expected);
    }

    // Only the TryCreate of this generator says that the ID validates its value.
    [Test]
    [Arguments(
        "[GeneratedCode(\"NetEvolve.Ids\", \"1.0\")] public static",
        "int value, out Good id, out string error",
        true
    )]
    [Arguments("public static", "int value, out Good id, out string error", false)]
    [Arguments("[GeneratedCode(\"Other\", \"1.0\")] public static", "int value, out Good id, out string error", false)]
    [Arguments("[System.Obsolete] public static", "int value, out Good id, out string error", false)]
    [Arguments(
        "[GeneratedCode(\"NetEvolve.Ids\", \"1.0\")] internal static",
        "int value, out Good id, out string error",
        false
    )]
    [Arguments("[GeneratedCode(\"NetEvolve.Ids\", \"1.0\")] public static", "int value, out Good id", false)]
    [Arguments(
        "[GeneratedCode(\"NetEvolve.Ids\", \"1.0\")] public static",
        "long value, out Good id, out string error",
        false
    )]
    [Arguments(
        "[GeneratedCode(\"NetEvolve.Ids\", \"1.0\")] public static",
        "int value, out int id, out string error",
        false
    )]
    public async Task Create_TryCreate_CountsAsValidationOnlyWhenGenerated(
        string modifiers,
        string parameters,
        bool expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(parameters);
        var error = parameters.Contains("error", StringComparison.Ordinal) ? "error = \"\"; " : "";
        var source = HandWritten($"{modifiers} bool TryCreate({parameters}) {{ id = default; {error}return true; }}");

        var model = Recognize(source, "Good", [], "Infra", cancellationToken);

        _ = await Assert.That(model!.HasValidate).IsEqualTo(expected);
    }

    // `protected internal` is accessible for a friend assembly, but the generated extensions could not name the type.
    [Test]
    public async Task Request_ForAnIdThatBreaksARule_GeneratesNoFileForIt(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "Domain" + Guid.NewGuid().ToString("N"),
            HandWritten("")
                .Replace(
                    "[Id<int>] public struct Good",
                    "[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"Infra\")]\n"
                        + "public class Outer { [Id<int>] protected internal struct Good",
                    StringComparison.Ordinal
                ) + "}",
            cancellationToken: cancellationToken
        );
        var compilation = GeneratorHarness.CreateCompilation(
            "Infra",
            "using NetEvolve.Ids;\n[assembly: IdSupportEntityFramework<Outer.Good>]",
            [.. GeneratorHarness.EfCoreReferences(), MetadataReference.CreateFromImage(domain)],
            cancellationToken
        );

        var result = GeneratorHarness.Run(compilation, cancellationToken).Driver.GetRunResult();

        _ = await Assert
            .That(result.GeneratedTrees.Where(t => t.FilePath.Contains("Good", StringComparison.Ordinal)))
            .IsEmpty();
    }

    private static string HandWritten(string member) => $$"""
        using NetEvolve.Ids;
        using System.CodeDom.Compiler;
        [Id<int>] public struct Good
        {
            public Good(int value) { }
            public int Value { get; }
            public static explicit operator int(Good id) => 0;
            public static explicit operator Good(int value) => default;
            {{member}}
        }
        """;

    private static IdDeclaration? Recognize(
        string domainSource,
        string metadataName,
        MetadataReference[] references,
        string infraName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "Domain" + Guid.NewGuid().ToString("N"),
            domainSource,
            references,
            cancellationToken
        );
        var compilation = GeneratorHarness.CreateCompilation(
            infraName,
            string.Empty,
            [.. references, MetadataReference.CreateFromImage(domain)],
            cancellationToken
        );
        return ForeignIdFactory.Create(compilation, compilation.GetTypeByMetadataName(metadataName)!);
    }
}
