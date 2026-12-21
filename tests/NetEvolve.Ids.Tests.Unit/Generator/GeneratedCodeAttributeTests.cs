namespace NetEvolve.Ids.Tests.Unit.Generator;

using Microsoft.CodeAnalysis;

public class GeneratedCodeAttributeTests
{
    private const string GeneratedCode = "System.CodeDom.Compiler.GeneratedCodeAttribute";
    private const string ExcludeFromCodeCoverage = "System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute";

    [Test]
    [Arguments("int")]
    [Arguments("string")]
    [Arguments("System.Guid")]
    public async Task Id_Generated_CarriesBothAttributesOnceOnTheTypeAndNotOnItsMembers(
        string backingType,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = $$"""
            using NetEvolve.Ids;

            namespace Shop;

            [Id<{{backingType}}>]
            [IdSupportSystemTextJson]
            [IdSupportTypeConverter]
            public partial struct OrderId
            {
                public string Handwritten() => "x";
            }
            """;
        var (updated, id) = Generate(source, "Shop.OrderId", cancellationToken);

        _ = await Assert.That(Errors(updated)).IsEmpty();
        _ = await Assert.That(Count(id, GeneratedCode)).IsEqualTo(1);
        _ = await Assert.That(Count(id, ExcludeFromCodeCoverage)).IsEqualTo(1);

        var userTree = updated.SyntaxTrees.First();
        var generated = id.GetMembers()
            .Where(m => IsDeclaredMember(m) && !m.DeclaringSyntaxReferences.All(r => r.SyntaxTree == userTree))
            .ToList();
        // Never an empty pass: the ID has a good number of generated members.
        _ = await Assert.That(generated.Count).IsGreaterThan(20);
        foreach (var member in generated)
        {
            if (member is INamedTypeSymbol)
            {
                // A generated nested type is complete and keeps its own attributes.
                _ = await Assert.That(Count(member, GeneratedCode)).IsEqualTo(1);
                _ = await Assert.That(Count(member, ExcludeFromCodeCoverage)).IsEqualTo(1);
                continue;
            }

            _ = await Assert.That(Count(member, GeneratedCode)).IsEqualTo(0).Because($"{member}");
            _ = await Assert.That(Count(member, ExcludeFromCodeCoverage)).IsEqualTo(0).Because($"{member}");
        }
    }

    [Test]
    [Arguments("", "")]
    [Arguments("[System.CodeDom.Compiler.GeneratedCode(\"user\", \"1\")]", "")]
    [Arguments("[global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"user\", \"1\")]", "")]
    [Arguments("[CodeDom.GeneratedCode(\"user\", \"1\")]", "")]
    [Arguments("[GC(\"user\", \"1\")]", "")]
    [Arguments("", "[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]")]
    [Arguments("", "[ExcludeFromCodeCoverageAttribute]")]
    [Arguments("", "[Cov]")]
    [Arguments("[GC(\"user\", \"1\")]", "[Cov]")]
    [Arguments("[System.CodeDom.Compiler.GeneratedCodeAttribute(\"user\", \"1\")]", "[ExcludeFromCodeCoverage]")]
    public async Task Id_UserAlreadyHasAttributes_AreNotRepeatedAndTheOtherOneIsStillGenerated(
        string userGeneratedCode,
        string userCoverage,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(userGeneratedCode);
        ArgumentNullException.ThrowIfNull(userCoverage);
        var source = $$"""
            using System.Diagnostics.CodeAnalysis;
            using CodeDom = System.CodeDom.Compiler;
            using GC = System.CodeDom.Compiler.GeneratedCodeAttribute;
            using Cov = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;
            using NetEvolve.Ids;

            namespace Shop;

            {{userGeneratedCode}}
            {{userCoverage}}
            [Id<int>]
            [IdSupportSystemTextJson]
            public partial struct OrderId;
            """;
        var (updated, id) = Generate(source, "Shop.OrderId", cancellationToken);

        // A repeated attribute would be CS0579.
        _ = await Assert.That(Errors(updated)).IsEmpty();
        _ = await Assert.That(Count(id, GeneratedCode)).IsEqualTo(1);
        _ = await Assert.That(Count(id, ExcludeFromCodeCoverage)).IsEqualTo(1);
        // The attribute of the user is the one that stays.
        var userTree = updated.SyntaxTrees.First();
        _ = await Assert
            .That(
                id.GetAttributes()
                    .Single(a => a.AttributeClass?.ToDisplayString() == GeneratedCode)
                    .ApplicationSyntaxReference?.SyntaxTree == userTree
            )
            .IsEqualTo(userGeneratedCode.Length > 0);
        _ = await Assert
            .That(
                id.GetAttributes()
                    .Single(a => a.AttributeClass?.ToDisplayString() == ExcludeFromCodeCoverage)
                    .ApplicationSyntaxReference?.SyntaxTree == userTree
            )
            .IsEqualTo(userCoverage.Length > 0);
    }

    [Test]
    [Arguments("namespace Shop { [Id<int>] public partial struct OrderId { } }", "Shop.OrderId")]
    [Arguments("[Id<string>] partial struct OrderId { }", "OrderId")]
    [Arguments(
        "namespace Shop { public partial class Outer { [Id<System.Guid>] internal partial struct OrderId { } } }",
        "Shop.Outer+OrderId"
    )]
    public async Task Id_NestedAndGlobalDeclarations_CarryTheAttributesOnce(
        string declaration,
        string metadataName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (updated, id) = Generate("using NetEvolve.Ids;\n" + declaration, metadataName, cancellationToken);

        _ = await Assert.That(Errors(updated)).IsEmpty();
        _ = await Assert.That(Count(id, GeneratedCode)).IsEqualTo(1);
        _ = await Assert.That(Count(id, ExcludeFromCodeCoverage)).IsEqualTo(1);
    }

    private static (Compilation Compilation, INamedTypeSymbol Id) Generate(
        string source,
        string metadataName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation("Consumer", source, cancellationToken: cancellationToken);
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        return (updated, updated.GetTypeByMetadataName(metadataName)!);
    }

    private static List<Diagnostic> Errors(Compilation compilation) =>
        [.. compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error)];

    private static bool IsDeclaredMember(ISymbol member) =>
        !member.IsImplicitlyDeclared && member is not IMethodSymbol { AssociatedSymbol: not null };

    private static int Count(ISymbol symbol, string name) =>
        symbol.GetAttributes().Count(a => a.AttributeClass?.ToDisplayString() == name);
}
