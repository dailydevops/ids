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
    public async Task Id_GeneratedMembers_CarryBothAttributesAndUserMembersDoNot(
        string backingType,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = $$"""
            using NetEvolve.Ids;

            namespace Shop;

            [Id<{{backingType}}>]
            public partial struct OrderId
            {
                public string Handwritten() => "x";

                public string HandwrittenProperty => "y";
            }
            """;
        var compilation = GeneratorHarness.CreateCompilation("Consumer", source, cancellationToken: cancellationToken);
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        var id = updated.GetTypeByMetadataName("Shop.OrderId")!;
        var userTree = updated.SyntaxTrees.First();

        var generated = new List<ISymbol>();
        var user = new List<ISymbol>();
        foreach (var member in id.GetMembers().Where(IsDeclaredMember))
        {
            var isUser = member.DeclaringSyntaxReferences.All(r => r.SyntaxTree == userTree);
            (isUser ? user : generated).Add(member);
        }

        // Never an empty pass: the ID has a good number of generated members and exactly the two of the user.
        _ = await Assert.That(generated.Count).IsGreaterThan(20);
        _ = await Assert.That(user.Select(static m => m.Name)).IsEquivalentTo(["Handwritten", "HandwrittenProperty"]);

        foreach (var member in generated)
        {
            _ = await Assert
                .That(HasAttribute(member, GeneratedCode))
                .IsTrue()
                .Because($"{member} lacks GeneratedCode");
            // ExcludeFromCodeCoverage is not valid on a field.
            _ = await Assert
                .That(HasAttribute(member, ExcludeFromCodeCoverage) || member is IFieldSymbol)
                .IsTrue()
                .Because($"{member} lacks ExcludeFromCodeCoverage");
        }

        foreach (var member in user)
        {
            _ = await Assert.That(HasAttribute(member, GeneratedCode)).IsFalse();
            _ = await Assert.That(HasAttribute(member, ExcludeFromCodeCoverage)).IsFalse();
        }
    }

    private static bool IsDeclaredMember(ISymbol member) =>
        !member.IsImplicitlyDeclared && member is not IMethodSymbol { AssociatedSymbol: not null };

    private static bool HasAttribute(ISymbol symbol, string name) =>
        symbol.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == name);
}
