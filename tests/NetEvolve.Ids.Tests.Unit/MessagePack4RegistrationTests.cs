namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// The registration for MessagePack 4: options cannot be extended there (the factory in them is private), so the generator
/// emits a factory for <c>MessagePackFormatterFactory.Combine</c>.
/// </summary>
public class MessagePack4RegistrationTests
{
    private const string HintName = "IdMessagePackFormatterFactories.g.cs";

    private const string Ids = """
        namespace Shop
        {
            [Id<int>] public partial struct OrderId;
            [Id<System.Guid>] internal partial struct CustomerId;
            public partial class Outer { [Id<long>] internal partial struct LineId; }
        }
        [Id<string>] partial struct GlobalId;
        """;

    [Test]
    [Arguments(LanguageVersion.CSharp13, "ref")]
    [Arguments(LanguageVersion.CSharp12, "downlevel")]
    public async Task Snapshot_ReachableIds(LanguageVersion language, string name, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sources = MessagePack4FormatterTests
            .Generate(
                Ids,
                [GeneratorHarness.CreateReference(MessagePackReferences.V4, cancellationToken)],
                language,
                cancellationToken
            )
            .Sources;

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).IsNotEmpty();
        _ = await Verify(text, "cs").UseTextForParameters(name);
    }

    [Test]
    public async Task Factory_RefStructBuffers_OverridesTheGenericMemberOfTheLibrary(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = RegistrationText(Ids, LanguageVersion.CSharp13, cancellationToken);

        _ = await Assert
            .That(text)
            .Contains("public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(global::System.Type type)");
        _ = await Assert.That(text).DoesNotContain("Compatible");
    }

    [Test]
    public async Task Factory_WithoutRefStructBuffers_DispatchesTheTypeBasedMemberOverTheCompatiblePairs(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = RegistrationText(Ids, LanguageVersion.CSharp12, cancellationToken);

        _ = await Assert
            .That(text)
            .Contains("private static object? Create<TWriteBuffer, TReadBuffer>(global::System.Type type)");
        _ = await Assert
            .That(text)
            .Contains(
                "return Create<global::SerializerFoundation.CompatibleArrayPoolListWriteBuffer, global::SerializerFoundation.CompatibleReadOnlySpanReadBuffer>(valueType);"
            );
        _ = await Assert.That(text).DoesNotContain("override object? CreateFormatter<");
        _ = await Assert.That(text).DoesNotContain("MakeGenericType");
    }

    [Test]
    public async Task Factory_MessagePack3_KeepsTheExtensionOnTheOptions(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = MessagePack4FormatterTests
            .Generate(
                Ids,
                [GeneratorHarness.CreateReference(MessagePackReferences.Current, cancellationToken)],
                default,
                cancellationToken
            )
            .Sources;

        _ = await Assert.That(sources.Any(s => s.HintName == HintName)).IsFalse();
        _ = await Assert.That(sources.Any(s => s.HintName == "IdMessagePackSerializerOptionsExtensions.g.cs")).IsTrue();
    }

    [Test]
    [Arguments(LanguageVersion.Default)]
    [Arguments(LanguageVersion.CSharp12)]
    public async Task RealMessagePack4_Factory_Compiles(LanguageVersion language, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (_, compilation) = MessagePack4FormatterTests.Generate(
            Ids,
            [.. MessagePackReferences.RealV4()],
            language,
            cancellationToken
        );

        _ = await Assert
            .That(compilation.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error))
            .IsEmpty();
    }

    // The foreign ID has no attribute, so the factory is the only way to register it. Its formatter is emitted next to it.
    [Test]
    [Arguments(LanguageVersion.Default)]
    [Arguments(LanguageVersion.CSharp12)]
    public async Task RealMessagePack4_ForeignId_IsServedByTheFactoryAndCompiles(
        LanguageVersion language,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "DomainAssembly",
            "using NetEvolve.Ids;\nnamespace Domain { [Id<int>] public partial struct OrderId; }",
            cancellationToken: cancellationToken
        );
        var compilation = CSharpCompilation.Create(
            "Infra",
            [
                CSharpSyntaxTree.ParseText(
                    "using NetEvolve.Ids;\n[assembly: IdSupportMessagePack<Domain.OrderId>]",
                    new CSharpParseOptions(language),
                    cancellationToken: cancellationToken
                ),
            ],
            [
                .. GeneratorHarness.CreateCompilation("probe", "", cancellationToken: cancellationToken).References,
                .. MessagePackReferences.RealV4(),
                MetadataReference.CreateFromImage(domain),
            ],
            GeneratorHarness.CreateOptions(OutputKind.DynamicallyLinkedLibrary)
        );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken, new CSharpParseOptions(language));

        var result = driver.GetRunResult().Results.Single();
        var registration = result.GeneratedSources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert
            .That(registration)
            .Contains(
                "new global::NetEvolve.Ids.ForeignIds.Domain_OrderId.MessagePackFormatter<TWriteBuffer, TReadBuffer>()"
            );
        _ = await Assert
            .That(updated.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error))
            .IsEmpty();
    }

    private static string RegistrationText(
        string source,
        LanguageVersion language,
        CancellationToken cancellationToken
    ) =>
        MessagePack4FormatterTests
            .Generate(
                source,
                [GeneratorHarness.CreateReference(MessagePackReferences.V4, cancellationToken)],
                language,
                cancellationToken
            )
            .Sources.Single(s => s.HintName == HintName)
            .SourceText.ToString();
}
