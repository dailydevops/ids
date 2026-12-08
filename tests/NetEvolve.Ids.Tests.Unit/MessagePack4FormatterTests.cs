namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// The formatter of an ID for MessagePack 4, where the interface takes the buffers as type arguments. The text is checked
/// against a stand-in of the library; that it compiles against the real assemblies of MessagePack 3 and 4 is checked here
/// too, and that it runs against 4 by the integration tests.
/// </summary>
public class MessagePack4FormatterTests
{
    private const string HintSuffix = ".MessagePack.g.cs";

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
    [Arguments("byte", "ReadByte", "WriteByte")]
    [Arguments("sbyte", "ReadSByte", "WriteSByte")]
    [Arguments("short", "ReadInt16", "WriteInt16")]
    [Arguments("ushort", "ReadUInt16", "WriteUInt16")]
    [Arguments("int", "ReadInt32", "WriteInt32")]
    [Arguments("uint", "ReadUInt32", "WriteUInt32")]
    [Arguments("long", "ReadInt64", "WriteInt64")]
    [Arguments("ulong", "ReadUInt64", "WriteUInt64")]
    public async Task Formatter_Integer_UsesTheBufferMethodsOfTheRawType(
        string backing,
        string read,
        string write,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = FormatterText($"[Id<{backing}>] partial struct OrderId;", default, cancellationToken);

        _ = await Assert.That(text).Contains($"WriteBufferExtensions.{write}(ref buffer, value.Value)");
        _ = await Assert
            .That(text)
            .Contains($"new OrderId(global::MessagePack.ReadBufferExtensions.{read}(ref buffer))");
        _ = await Assert.That(text).DoesNotContain("GetFormatter<");
    }

    [Test]
    public async Task Formatter_ReferenceOfMessagePack4_NamesTheOpenGenericFormatterInTheAttribute(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = FormatterText("[Id<int>] partial struct OrderId;", default, cancellationToken);

        _ = await Assert
            .That(text)
            .Contains("[global::MessagePack.MessagePackFormatter(typeof(OrderId.MessagePackFormatter<,>))]");
        _ = await Assert.That(text).DoesNotContain("MessagePack.Formatters");
    }

    [Test]
    public async Task Formatter_LanguageVersionWithAllowsRefStruct_ConstrainsTheBuffersLikeTheLibrary(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = FormatterText("[Id<int>] partial struct OrderId;", LanguageVersion.CSharp13, cancellationToken);

        _ = await Assert
            .That(text)
            .Contains("where TWriteBuffer : struct, global::SerializerFoundation.IWriteBuffer, allows ref struct");
        _ = await Assert
            .That(text)
            .Contains("where TReadBuffer : struct, global::SerializerFoundation.IReadBuffer, allows ref struct");
    }

    // The language of the consumer decides: the keyword does not exist before C# 13.
    [Test]
    public async Task Formatter_LanguageVersionBeforeAllowsRefStruct_OmitsTheKeyword(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = FormatterText("[Id<int>] partial struct OrderId;", LanguageVersion.CSharp12, cancellationToken);

        _ = await Assert
            .That(text)
            .Contains("where TWriteBuffer : struct, global::SerializerFoundation.IWriteBuffer\n");
        _ = await Assert.That(text).Contains("where TReadBuffer : struct, global::SerializerFoundation.IReadBuffer\n");
        _ = await Assert.That(text).DoesNotContain("allows ref struct");
    }

    [Test]
    public async Task Formatter_UserDeclaredNestedType_KeepsOnlyTheAttribute(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = FormatterText(
            "[Id<int>] partial struct OrderId { public sealed class MessagePackFormatter<TW, TR> { } }",
            default,
            cancellationToken
        );

        _ = await Assert
            .That(text)
            .Contains("[global::MessagePack.MessagePackFormatter(typeof(OrderId.MessagePackFormatter<,>))]");
        _ = await Assert.That(text).DoesNotContain("IMessagePackFormatter");
    }

    [Test]
    public async Task Formatter_UserAppliedAttribute_GeneratesNothing(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>, MessagePack.MessagePackFormatter(typeof(OrderId))] partial struct OrderId;",
            [GeneratorHarness.CreateReference(MessagePackReferences.V4, cancellationToken)],
            default,
            cancellationToken
        ).Sources;

        _ = await Assert.That(sources.Where(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))).IsEmpty();
    }

    [Test]
    [Arguments("int", "LanguageVersion.Default")]
    [Arguments("string", "LanguageVersion.Default")]
    [Arguments("System.Guid", "LanguageVersion.Default")]
    [Arguments("ByteAether.Ulid.Ulid", "LanguageVersion.Default")]
    [Arguments("ulong", "LanguageVersion.CSharp12")]
    [Arguments("string", "LanguageVersion.CSharp12")]
    [Arguments("System.Guid", "LanguageVersion.CSharp12")]
    public async Task RealMessagePack4_GeneratedFormatter_Compiles(
        string backing,
        string language,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (_, compilation) = Generate(
            $"namespace Shop {{ [Id<{backing}>] public partial struct OrderId; }}",
            [.. MessagePackReferences.RealV4()],
            Version(language),
            cancellationToken
        );

        _ = await Assert.That(Errors(compilation)).IsEmpty();
    }

    // The formatter of an ID in MessagePack 3 is the one it always was; this is the contract that the compile check protects.
    [Test]
    [Arguments("int")]
    [Arguments("string")]
    [Arguments("System.Guid")]
    [Arguments("ByteAether.Ulid.Ulid")]
    public async Task RealMessagePack3_GeneratedFormatter_StillCompiles(
        string backing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, compilation) = Generate(
            $"namespace Shop {{ [Id<{backing}>] public partial struct OrderId; }}",
            [.. MessagePackReferences.RealV3()],
            default,
            cancellationToken
        );

        _ = await Assert.That(Errors(compilation)).IsEmpty();
        _ = await Assert
            .That(sources.Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal)).SourceText.ToString())
            .Contains("global::MessagePack.Formatters.IMessagePackFormatter<OrderId>");
    }

    private static LanguageVersion Version(string name) =>
        name == "LanguageVersion.CSharp12" ? LanguageVersion.CSharp12 : LanguageVersion.Default;

    private static List<Diagnostic> Errors(Compilation compilation) =>
        [.. compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error)];

    private static string FormatterText(string source, LanguageVersion language, CancellationToken cancellationToken) =>
        Generate(
            source,
            [GeneratorHarness.CreateReference(MessagePackReferences.V4, cancellationToken)],
            language,
            cancellationToken
        )
            .Sources.Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))
            .SourceText.ToString();

    private static async Task Snapshot(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            declaration,
            [GeneratorHarness.CreateReference(MessagePackReferences.V4, cancellationToken)],
            default,
            cancellationToken
        ).Sources;

        var generated = sources.Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal));
        _ = await Assert.That(generated.SourceText.ToString()).IsNotEmpty();
        _ = await Verify(generated.SourceText.ToString(), "cs");
    }

    internal static (List<GeneratedSourceResult> Sources, Compilation Compilation) Generate(
        string source,
        IEnumerable<MetadataReference> messagePack,
        LanguageVersion language,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = CSharpCompilation.Create(
            "Consumer",
            [
                CSharpSyntaxTree.ParseText(
                    "using NetEvolve.Ids;\n" + source,
                    new CSharpParseOptions(language),
                    cancellationToken: cancellationToken
                ),
            ],
            [
                .. GeneratorHarness.CreateCompilation("probe", "", cancellationToken: cancellationToken).References,
                .. MessagePackReferences.Ulid(),
                .. messagePack,
            ],
            GeneratorHarness.CreateOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken, new CSharpParseOptions(language));
        return (
            [
                .. driver
                    .GetRunResult()
                    .Results.Single()
                    .GeneratedSources.Where(s => s.HintName != MarkerAttributes.HintName),
            ],
            updated
        );
    }
}
