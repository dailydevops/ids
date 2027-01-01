namespace NetEvolve.Ids.Tests.Unit.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using NetEvolve.Ids.Tests.Unit.Generator;

public class CodeFixTests
{
    private const string Using = "using NetEvolve.Ids;\n";

    [Test]
    [Arguments("[Id<int>] struct OrderId { }", "[Id<int>] partial struct OrderId { }")]
    [Arguments(
        "/// <summary>Order.</summary>\n[Id<int>]\n// own\npublic struct OrderId { } // end",
        "/// <summary>Order.</summary>\n[Id<int>]\n// own\npublic partial struct OrderId { } // end"
    )]
    [Arguments(
        "[Id<int>]\n// own\nstruct /* name */ OrderId { }",
        "[Id<int>]\n// own\npartial struct /* name */ OrderId { }"
    )]
    [Arguments(
        "partial class Outer\n{\n    [Id<int>]\n    internal struct OrderId { }\n}",
        "partial class Outer\n{\n    [Id<int>]\n    internal partial struct OrderId { }\n}"
    )]
    public Task NotPartial_AddsPartial(string source, string expected, CancellationToken cancellationToken) =>
        Fixes("NEID0001", source, expected, cancellationToken);

    [Test]
    public Task NotPartial_FixAll(CancellationToken cancellationToken) =>
        FixesAll(
            "NEID0001",
            ["[Id<int>] struct OrderId { }\n[Id<int>] struct ItemId { }", "[Id<int>] struct UserId { }"],
            [
                "[Id<int>] partial struct OrderId { }\n[Id<int>] partial struct ItemId { }",
                "[Id<int>] partial struct UserId { }",
            ],
            cancellationToken
        );

    // The generator diagnostic itself is fixable too, for an IDE that offers fixes for it.
    [Test]
    public async Task GeneratorDiagnostic_OffersTheFix(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, Using + "[Id<int>] struct OrderId { }");
        var diagnostic = (await CodeFixHarness.GetDiagnosticsAsync(solution, cancellationToken)).Single(d =>
            d.Id == "NEID0001"
        );

        var actions = await CodeFixHarness.GetActionsAsync(solution, diagnostic, cancellationToken);

        _ = await Assert.That(actions.Count).IsEqualTo(1);
    }

    [Test]
    [Arguments("[Id<int>] partial class OrderId { }", "[Id<int>] partial struct OrderId { }")]
    [Arguments("[Id<int>] partial record OrderId { }", "[Id<int>] partial struct OrderId { }")]
    [Arguments("[Id<int>] partial record struct OrderId { }", "[Id<int>] partial struct OrderId { }")]
    [Arguments("[Id<int>] partial record class OrderId { }", "[Id<int>] partial struct OrderId { }")]
    [Arguments("[Id<int>] public sealed partial class OrderId { }", "[Id<int>] public partial struct OrderId { }")]
    [Arguments(
        "// head\n[Id<int>]\nsealed partial class OrderId\n{\n    // body\n}",
        "// head\n[Id<int>]\npartial struct OrderId\n{\n    // body\n}"
    )]
    [Arguments(
        "[Id<int>]\n// own\npartial record /* kind */ struct /* name */ OrderId { } // end",
        "[Id<int>]\n// own\npartial struct /* kind */  /* name */ OrderId { } // end"
    )]
    public Task NotPlainStruct_ChangesToStruct(string source, string expected, CancellationToken cancellationToken) =>
        Fixes("NEID0002", source, expected, cancellationToken);

    [Test]
    public Task NotPlainStruct_SemicolonBody_StaysValid(CancellationToken cancellationToken) =>
#if ROSLYN4_4
        // C# 11 has no `struct X;`.
        Fixes(
            "NEID0002",
            "[Id<int>] partial record OrderId;",
            "[Id<int>] partial struct OrderId { }",
            cancellationToken
        );
#else
        Fixes("NEID0002", "[Id<int>] partial record OrderId;", "[Id<int>] partial struct OrderId;", cancellationToken);
#endif

    [Test]
    public async Task NotPlainStruct_SemicolonBodyInCSharp11_GetsBraces(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, Using + "[Id<int>] partial record OrderId; // end");
        solution = solution.WithProjectParseOptions(
            solution.ProjectIds.Single(),
            new CSharpParseOptions(LanguageVersion.CSharp11)
        );

        var changed = await CodeFixHarness.FixAsync(solution, "NEID0002", cancellationToken);

        await AssertFixed(
            changed,
            "NEID0002",
            [Using + "[Id<int>] partial struct OrderId { } // end"],
            cancellationToken
        );
    }

    // The type is not partial yet, which is a rule and a fix of its own.
    [Test]
    public async Task NotPlainStruct_SealedRightBeforeTheKeyword_KeepsTheComment(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, Using + "[Id<int>]\n// own\nsealed class OrderId { }");

        var changed = await CodeFixHarness.FixAsync(solution, "NEID0002", cancellationToken);

        _ = await Assert
            .That((await CodeFixHarness.GetSourcesAsync(changed, cancellationToken))[0])
            .IsEqualTo(Using + "[Id<int>]\n// own\nstruct OrderId { }");
    }

    // An IDE can ask for the fixes of a diagnostic whose code changed in the meantime.
    [Test]
    [Arguments("NEID0001", "[Id<int>] struct OrderId { }")]
    [Arguments("NEID0002", "[Id<int>] partial class OrderId { }")]
    [Arguments("NEID0006", "[Id<int>] partial struct OrderId { }\nclass D { OrderId M() => default; }")]
    public async Task OutdatedDiagnostic_OffersNoFix(string id, string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, $"{Using}{source}\nclass C {{ object? N() => null; }}");
        var diagnostic = (await CodeFixHarness.GetDiagnosticsAsync(solution, cancellationToken)).First(d => d.Id == id);
        var tree = (await solution.Projects.Single().Documents.Single().GetSyntaxTreeAsync(cancellationToken))!;
        var start = (await tree.GetTextAsync(cancellationToken))
            .ToString()
            .LastIndexOf("null", StringComparison.Ordinal);
        var outdated = Diagnostic.Create(
            diagnostic.Descriptor,
            Location.Create(tree, new TextSpan(start, "null".Length)),
            diagnostic.Properties
        );

        _ = await Assert.That(await CodeFixHarness.GetActionsAsync(solution, outdated, cancellationToken)).IsEmpty();
    }

    [Test]
    public Task NotPlainStruct_SplitType_ChangesEveryPart(CancellationToken cancellationToken) =>
        FixesAll(
            "NEID0002",
            ["[Id<int>] partial class OrderId { }", "partial class OrderId { int A => 1; }"],
            ["[Id<int>] partial struct OrderId { }", "partial struct OrderId { int A => 1; }"],
            cancellationToken
        );

    [Test]
    public Task NotPlainStruct_FixAll(CancellationToken cancellationToken) =>
        FixesAll(
            "NEID0002",
            [
                "partial class Outer\n{\n    [Id<int>] internal partial class OrderId { }\n    [Id<int>] internal partial record ItemId { }\n}",
            ],
            [
                "partial class Outer\n{\n    [Id<int>] internal partial struct OrderId { }\n    [Id<int>] internal partial struct ItemId { }\n}",
            ],
            cancellationToken
        );

    [Test]
    [Arguments("[Id<int>] partial interface OrderId { }")]
    [Arguments("[Id<int>] ref partial struct OrderId { }")]
    [Arguments("[Id<int>] partial class OrderId : System.IDisposable { public void Dispose() { } }")]
    [Arguments("[Id<int>] partial class OrderId { }\npartial class OrderId : object { }")]
    [Arguments("[Id<int>] partial record OrderId(int A);")]
    [Arguments("[Id<int>] static partial class OrderId { }")]
    [Arguments("[Id<int>] abstract partial class OrderId { }")]
    [Arguments("[Id<int>] partial class OrderId { protected int A; }")]
    public async Task NotPlainStruct_WithoutMechanicalFix_OffersNone(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, Using + source);
        var diagnostics = await CodeFixHarness.GetDiagnosticsAsync(solution, cancellationToken);
        var reported = diagnostics.Where(d => d.Id is "NEID0002" or "NEIDFIX").ToArray();

        _ = await Assert.That(reported.Any(d => d.Id == "NEID0002")).IsTrue();
        foreach (var diagnostic in reported)
        {
            _ = await Assert
                .That(await CodeFixHarness.GetActionsAsync(solution, diagnostic, cancellationToken))
                .IsEmpty();
        }
    }

    [Test]
    [Arguments(
        "class Outer { [Id<int>] internal partial struct OrderId { } }",
        "partial class Outer { [Id<int>] internal partial struct OrderId { } }"
    )]
    [Arguments(
        "// outer\npublic class Outer\n{\n    internal struct Middle { [Id<int>] public partial struct OrderId { } }\n}",
        "// outer\npublic partial class Outer\n{\n    internal partial struct Middle { [Id<int>] public partial struct OrderId { } }\n}"
    )]
    public Task ContainingTypeNotPartial_AddsPartialToEveryContainingType(
        string source,
        string expected,
        CancellationToken cancellationToken
    ) => Fixes("NEID0004", source, expected, cancellationToken);

    [Test]
    public Task ContainingTypeNotPartial_FixAll_SharedContainer(CancellationToken cancellationToken) =>
        FixesAll(
            "NEID0004",
            [
                "class Outer\n{\n    [Id<int>] internal partial struct OrderId { }\n    [Id<int>] internal partial struct ItemId { }\n}",
                "class Other { [Id<int>] internal partial struct UserId { } }",
            ],
            [
                "partial class Outer\n{\n    [Id<int>] internal partial struct OrderId { }\n    [Id<int>] internal partial struct ItemId { }\n}",
                "partial class Other { [Id<int>] internal partial struct UserId { } }",
            ],
            cancellationToken
        );

    [Test]
    [Arguments("[Id<int>] [Id<long>] partial struct OrderId { }", "[Id<int>] partial struct OrderId { }")]
    [Arguments("[Id<int>, Id<long>] partial struct OrderId { }", "[Id<int>] partial struct OrderId { }")]
    [Arguments(
        "[Id<int>]\n// why\n[Id<long>]\npartial struct OrderId { }",
        "[Id<int>]\n// why\npartial struct OrderId { }"
    )]
    [Arguments(
        "[Id<int>]\n[Id<long>] // why\npartial struct OrderId { }",
        "[Id<int>]\n // why\npartial struct OrderId { }"
    )]
    [Arguments(
        "partial class Outer\n{\n    [Id<int>]\n    [Id<long>]\n    internal partial struct OrderId { }\n}",
        "partial class Outer\n{\n    [Id<int>]\n    internal partial struct OrderId { }\n}"
    )]
    public Task DuplicateAttribute_IsRemoved(string source, string expected, CancellationToken cancellationToken) =>
        Fixes("NEID0005", source, expected, cancellationToken);

    [Test]
    public Task DuplicateAttribute_FixAll_SplitType(CancellationToken cancellationToken) =>
        FixesAll(
            "NEID0005",
            [
                "[Id<int>]\n[Id<long>]\n[Id<short>]\npartial struct OrderId { }",
                "[Id<byte>]\npartial struct OrderId { }",
            ],
            ["[Id<int>]\npartial struct OrderId { }", "partial struct OrderId { }"],
            cancellationToken
        );

    [Test]
    [Arguments("default", "OrderId.Empty")]
    [Arguments("default(OrderId)", "OrderId.Empty")]
    [Arguments("new OrderId()", "OrderId.Empty")]
    [Arguments("new()", "OrderId.Empty")]
    [Arguments("/* a */ default /* b */", "/* a */ OrderId.Empty /* b */")]
    public Task DefaultId_IsReplacedByEmpty(string expression, string expected, CancellationToken cancellationToken) =>
        Fixes(
            "NEID0006",
            $"[Id<int>] partial struct OrderId {{ }}\nclass C {{ OrderId M() => {expression}; }}",
            $"[Id<int>] partial struct OrderId {{ }}\nclass C {{ OrderId M() => {expected}; }}",
            cancellationToken
        );

    [Test]
    public Task DefaultId_Nested_UsesAResolvableName(CancellationToken cancellationToken) =>
        Fixes(
            "NEID0006",
            "namespace A { public partial class Outer { [Id<int>] public partial struct OrderId { } } }\nclass C { object M() => new A.Outer.OrderId(); }",
            "namespace A { public partial class Outer { [Id<int>] public partial struct OrderId { } } }\nclass C { object M() => A.Outer.OrderId.Empty; }",
            cancellationToken
        );

    [Test]
    public Task DefaultId_FixAll(CancellationToken cancellationToken) =>
        FixesAll(
            "NEID0006",
            [
                "[Id<int>] partial struct OrderId { }\nclass C\n{\n    OrderId A() => default; // a\n    OrderId B() => new OrderId();\n}",
                "class D { OrderId M() => default(OrderId); }",
            ],
            [
                "[Id<int>] partial struct OrderId { }\nclass C\n{\n    OrderId A() => OrderId.Empty; // a\n    OrderId B() => OrderId.Empty;\n}",
                "class D { OrderId M() => OrderId.Empty; }",
            ],
            cancellationToken
        );

    [Test]
    [Arguments("void M(OrderId id = default) { }")]
    [Arguments("void M() { new OrderId(); }")]
    public async Task DefaultId_WhereEmptyDoesNotCompile_OffersNoFix(string member, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(
            null,
            $"{Using}[Id<int>] partial struct OrderId {{ }}\nclass C {{ {member} }}"
        );
        var diagnostic = (await CodeFixHarness.GetDiagnosticsAsync(solution, cancellationToken)).Single(d =>
            d.Id == "NEID0006"
        );

        _ = await Assert.That(await CodeFixHarness.GetActionsAsync(solution, diagnostic, cancellationToken)).IsEmpty();
    }

    [Test]
    [Arguments(
        "[Id<int>] [IdSupportEntityFramework] partial struct OrderId { }",
        "[Id<int>] partial struct OrderId { }"
    )]
    [Arguments(
        "[Id<int>, IdSupportEntityFramework] partial struct OrderId { }",
        "[Id<int>] partial struct OrderId { }"
    )]
    [Arguments(
        "[Id<int>]\n// keep\n[IdSupportEntityFramework]\npartial struct OrderId { }",
        "[Id<int>]\n// keep\npartial struct OrderId { }"
    )]
    [Arguments(
        "[assembly: IdSupportEntityFramework] // gone\n[Id<int>] partial struct OrderId { }",
        " // gone\n[Id<int>] partial struct OrderId { }"
    )]
    [Arguments(
        "[assembly: IdSupportEntityFramework]\n\n[Id<int>] partial struct OrderId { }",
        "\n[Id<int>] partial struct OrderId { }"
    )]
    public Task RedundantIntegration_IsRemoved(string source, string expected, CancellationToken cancellationToken) =>
        Fixes("NEID0008", source, expected, cancellationToken, GeneratorHarness.EfCoreReferences());

    [Test]
    public Task RedundantIntegration_FixAll_SplitType(CancellationToken cancellationToken) =>
        FixesAll(
            "NEID0008",
            [
                "[Id<int>]\n[IdSupportEntityFramework]\npartial struct OrderId { }\n[Id<int>] partial struct ItemId { }",
                "[IdSupportEntityFramework]\npartial struct ItemId { }",
            ],
            ["[Id<int>]\npartial struct OrderId { }\n[Id<int>] partial struct ItemId { }", "partial struct ItemId { }"],
            cancellationToken,
            GeneratorHarness.EfCoreReferences()
        );

    [Test]
    [Arguments(
        "[Id<int>] public partial struct OrderId { }",
        "[Id<int>] public partial struct OrderId : System.IFormattable { }"
    )]
    [Arguments(
        "[Id<int>]\npublic partial struct OrderId : System.IComparable<int>\n{\n    public int CompareTo(int other) => 0;\n}",
        "[Id<int>]\npublic partial struct OrderId : System.IComparable<int>, System.IFormattable\n{\n    public int CompareTo(int other) => 0;\n}"
    )]
    [Arguments(
        "[Id<int>]\npublic partial struct OrderId\n{\n    private static string? Validate(int value) => null;\n}",
        "[Id<int>]\npublic partial struct OrderId : System.IFormattable\n{\n    private static string? Validate(int value) => null;\n}"
    )]
    [Arguments(
        "[Id<int>]\n[IdInstance(\"One\", 1)]\npublic partial struct OrderId { }",
        "[Id<int>]\n[IdInstance(\"One\", 1)]\npublic partial struct OrderId : System.IFormattable { }"
    )]
    public Task RefitQueryId_DeclaresIFormattable(
        string source,
        string expected,
        CancellationToken cancellationToken
    ) => Fixes("NEID0017", source + RefitApi, expected + RefitApi, cancellationToken, [RefitStub.Reference()]);

    [Test]
    public Task RefitQueryId_FixAll_DeclaresItOnce(CancellationToken cancellationToken) =>
        FixesAll(
            "NEID0017",
            [
                "[Id<int>] partial struct OrderId { }",
                "partial class Api { public interface IApi { [Refit.Get(\"/o\")] System.Threading.Tasks.Task A(OrderId a, OrderId b); [Refit.Get(\"/p\")] System.Threading.Tasks.Task B(OrderId c); } }",
            ],
            [
                "[Id<int>] partial struct OrderId : System.IFormattable { }",
                "partial class Api { public interface IApi { [Refit.Get(\"/o\")] System.Threading.Tasks.Task A(OrderId a, OrderId b); [Refit.Get(\"/p\")] System.Threading.Tasks.Task B(OrderId c); } }",
            ],
            cancellationToken,
            [RefitStub.Reference()]
        );

    private const string RefitApi =
        "\ninterface IApi { [Refit.Get(\"/o\")] System.Threading.Tasks.Task M(OrderId id); }";

    private static async Task Fixes(
        string id,
        string source,
        string expected,
        CancellationToken cancellationToken,
        IEnumerable<MetadataReference>? references = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(references, Using + source);

        var fixedSolution = await CodeFixHarness.FixAsync(solution, id, cancellationToken);

        await AssertFixed(fixedSolution, id, [Using + expected], cancellationToken);
    }

    private static async Task FixesAll(
        string id,
        string[] sources,
        string[] expected,
        CancellationToken cancellationToken,
        IEnumerable<MetadataReference>? references = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(references, [.. sources.Select(s => Using + s)]);

        var fixedSolution = await CodeFixHarness.FixAllAsync(solution, id, cancellationToken);

        await AssertFixed(fixedSolution, id, [.. expected.Select(s => Using + s)], cancellationToken);
    }

    // The fixed source compiles and no longer reports the rule.
    private static async Task AssertFixed(
        Solution solution,
        string id,
        string[] expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sources = await CodeFixHarness.GetSourcesAsync(solution, cancellationToken);
        for (var i = 0; i < expected.Length; i++)
        {
            _ = await Assert.That(sources[i]).IsEqualTo(expected[i]);
        }

        var diagnostics = await CodeFixHarness.GetDiagnosticsAsync(solution, cancellationToken);
        _ = await Assert
            .That(diagnostics.Where(d => d.Id == id || d.Id == "NEIDFIX" || d.Severity == DiagnosticSeverity.Error))
            .IsEmpty();
    }
}
