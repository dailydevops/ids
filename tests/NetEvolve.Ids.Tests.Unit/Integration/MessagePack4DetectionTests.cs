namespace NetEvolve.Ids.Tests.Unit.Integration;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Integration;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>The detection of the major version of MessagePack: 4 moved the formatter interface and gave it three type arguments.</summary>
public class MessagePack4DetectionTests
{
    [Test]
    [SkipOnRoslyn44("allows ref struct needs C# 13")]
    public async Task Detection_MessagePack4_EnablesTheIntegration(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect(MessagePackReferences.V4, LanguageVersion.Default, cancellationToken);

        _ = await Assert.That(settings.Detected).IsEqualTo(Integrations.MessagePack);
        _ = await Assert.That(settings.Enabled).IsEqualTo(Integrations.MessagePack);
        _ = await Assert.That(settings.MessagePackShape).IsEqualTo(MessagePackShape.V4AllowsRefStruct);
    }

    [Test]
    public async Task Detection_MessagePack4WithCSharp12_HasNoRefStructBuffers(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect(MessagePackReferences.V4, TestSyntaxTree.CSharp12, cancellationToken);

        _ = await Assert.That(settings.MessagePackShape).IsEqualTo(MessagePackShape.V4);
    }

    [Test]
    public async Task Detection_MessagePack3_IsVersion3(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect(MessagePackReferences.Current, LanguageVersion.Default, cancellationToken);

        _ = await Assert.That(settings.Detected).IsEqualTo(Integrations.MessagePack);
        _ = await Assert.That(settings.MessagePackShape).IsEqualTo(MessagePackShape.V3);
    }

    [Test]
    public async Task Detection_NoMessagePack_HasNoShape(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect(
            "namespace Other { public class Unrelated { } }",
            LanguageVersion.Default,
            cancellationToken
        );

        _ = await Assert.That(settings.MessagePackShape).IsEqualTo(MessagePackShape.None);
    }

    [Test]
    [SkipOnRoslyn44("allows ref struct needs C# 13")]
    public async Task Detection_RealMessagePack4_IsDetected(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var compilation = CSharpCompilation.Create(
            "Consumer",
            [TestSyntaxTree.ParseText("", cancellationToken: cancellationToken)],
            [
                .. GeneratorHarness.CreateCompilation("probe", "", cancellationToken: cancellationToken).References,
                .. MessagePackReferences.RealV4(),
            ]
        );

        var settings = IntegrationDetector.Detect(compilation, cancellationToken);

        _ = await Assert.That(settings.Enabled).IsEqualTo(Integrations.MessagePack);
        _ = await Assert.That(settings.MessagePackShape).IsEqualTo(MessagePackShape.V4AllowsRefStruct);
    }

    [Test]
    public async Task Detection_RealMessagePack3_IsVersion3(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var compilation = CSharpCompilation.Create(
            "Consumer",
            [TestSyntaxTree.ParseText("", cancellationToken: cancellationToken)],
            [
                .. GeneratorHarness.CreateCompilation("probe", "", cancellationToken: cancellationToken).References,
                .. MessagePackReferences.RealV3(),
            ]
        );

        var settings = IntegrationDetector.Detect(compilation, cancellationToken);

        _ = await Assert.That(settings.Enabled).IsEqualTo(Integrations.MessagePack);
        _ = await Assert.That(settings.MessagePackShape).IsEqualTo(MessagePackShape.V3);
    }

    private static IntegrationSettings Detect(
        string reference,
        LanguageVersion language,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = CSharpCompilation.Create(
            "Consumer",
            [TestSyntaxTree.ParseText("", new CSharpParseOptions(language), cancellationToken: cancellationToken)],
            [
                .. GeneratorHarness.CreateCompilation("probe", "", cancellationToken: cancellationToken).References,
                GeneratorHarness.CreateReference(reference, cancellationToken),
            ]
        );
        return IntegrationDetector.Detect(compilation, cancellationToken);
    }
}
