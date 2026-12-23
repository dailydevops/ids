namespace NetEvolve.Ids.Tests.Unit.Foreign;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>How an ID of a referenced assembly with a hook is recognized: by its generated <c>TryCreate</c>.</summary>
public class ForeignHookTests
{
    private const string Request = "using NetEvolve.Ids;\n[assembly: IdSupportEntityFramework<Domain.OrderId>]";

    [Test]
    public async Task GeneratedTryCreate_EmitsTheUncheckedAccess(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var source = Generate(
            "[Id<int>] public partial struct OrderId { static int NormalizeInput(int value) => value; }",
            cancellationToken
        );

        _ = await Assert.That(source).Contains("UnsafeAccessorKind.Constructor");
    }

    // A TryCreate the user wrote is no marker: there is no private constructor behind it.
    [Test]
    [Arguments("[Id<int>] public partial struct OrderId;")]
    [Arguments(
        "[Id<int>] public partial struct OrderId { public static bool TryCreate(int value, out OrderId id, out string? error) { id = default; error = null; return true; } }"
    )]
    public async Task WithoutGeneratedTryCreate_CastsAsBefore(string id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var source = Generate(id, cancellationToken);

        _ = await Assert.That(source).DoesNotContain("UnsafeAccessor");
        _ = await Assert.That(source).Contains("value => (global::Domain.OrderId)value");
    }

    private static string Generate(string id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "DomainAssembly",
            $"#nullable enable\nusing NetEvolve.Ids;\nnamespace Domain {{ {id} }}",
            cancellationToken: cancellationToken
        );
        var compilation = GeneratorHarness.CreateCompilation(
            "Infra",
            Request,
            [.. GeneratorHarness.EfCoreReferences(), MetadataReference.CreateFromImage(domain)],
            cancellationToken
        );
        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        _ = GeneratorHarness.Load(updated);
        return driver
            .GetRunResult()
            .Results.Single()
            .GeneratedSources.Single(s => s.HintName == "Domain.OrderId.Foreign.g.cs")
            .SourceText.ToString();
    }
}
