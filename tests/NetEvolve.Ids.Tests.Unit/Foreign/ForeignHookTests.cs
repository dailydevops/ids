namespace NetEvolve.Ids.Tests.Unit.Foreign;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;
using NetEvolve.Ids.Tests.Unit.Integration;

/// <summary>How an ID of a referenced assembly with a hook is recognized: by the generated marker type.</summary>
public class ForeignHookTests
{
    private const string OwnTryCreate =
        "public static bool TryCreate(int value, out OrderId id, out string? error) { id = default; error = null; return true; }";

    [Test]
    [Arguments("EntityFramework")]
#if !ROSLYN4_4 // The generated Dapper registration needs C# 12.
    [Arguments("Dapper")]
#endif
    public async Task HookWithOwnTryCreate_EmitsTheUncheckedAccess(
        string integration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var source = Generate(
            $"[Id<int>] public partial struct OrderId {{ static string? Validate(int value) => null; {OwnTryCreate} }}",
            cancellationToken,
            integration
        );

        _ = await Assert.That(source).Contains("UnsafeAccessorKind.Constructor");
    }

    // The unchecked constructor steps aside for one of the user with the same parameters, so the accessor has to follow.
    [Test]
    public async Task HookWithMarkedConstructorOfTheUser_AccessesTheGeneratedOne(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var source = Generate(
            "[Id<int>] public partial struct OrderId { static string? Validate(int value) => null; private OrderId(int value, System.ValueTuple unused) => _value = value; }",
            cancellationToken
        );

        _ = await Assert
            .That(source)
            .Contains("Unchecked(int value, global::System.ValueTuple unused0, global::System.ValueTuple unused1);");
    }

    // A primary constructor is the constructor of the user: there is no unchecked one.
    [Test]
    [SkipOnRoslyn44("a primary constructor needs C# 12")]
    public async Task HookWithPrimaryConstructor_CastsAsBefore(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var source = Generate(
            "[Id<int>] public partial struct OrderId(int value) { private readonly int _value = value; static string? Validate(int value) => null; }",
            cancellationToken
        );

        _ = await Assert.That(source).DoesNotContain("UnsafeAccessor");
    }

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

    // A TryCreate the user wrote is no marker: without a hook there is no private constructor behind it.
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

    private static string Generate(
        string id,
        CancellationToken cancellationToken,
        string integration = "EntityFramework"
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "DomainAssembly",
            $"#nullable enable\nusing NetEvolve.Ids;\nnamespace Domain {{ {id} }}",
            cancellationToken: cancellationToken
        );
        var compilation = GeneratorHarness.CreateCompilation(
            "Infra",
            $"using NetEvolve.Ids;\n[assembly: IdSupport{integration}<Domain.OrderId>]",
            [
                .. GeneratorHarness.EfCoreReferences(),
                GeneratorHarness
                    .CreateCompilation(
                        "Dapper",
                        DapperReferences.Current,
                        GeneratorHarness.EfCoreReferences(),
                        cancellationToken
                    )
                    .ToMetadataReference(),
                MetadataReference.CreateFromImage(domain),
            ],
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
