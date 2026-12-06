namespace NetEvolve.Ids.Tests.Unit;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

public class GeneratedSourceTests
{
    [Test]
    [Arguments(Accessibility.Public, "public ")]
    [Arguments(Accessibility.Internal, "internal ")]
    [Arguments(Accessibility.Private, "private ")]
    [Arguments(Accessibility.Protected, "protected ")]
    [Arguments(Accessibility.ProtectedAndInternal, "private protected ")]
    [Arguments(Accessibility.ProtectedOrInternal, "protected internal ")]
    [Arguments(Accessibility.NotApplicable, "")]
    public async Task GetAccessibility_ReturnsKeyword(Accessibility accessibility, string expected) =>
        _ = await Assert.That(GeneratedSource.GetAccessibility(accessibility)).IsEqualTo(expected);

    [Test]
    [Arguments("Shop.Orders", "Shop.Orders.Outer.Inner.OrderId.EfCore.g.cs")]
    [Arguments(null, "Outer.Inner.OrderId.EfCore.g.cs")]
    public async Task GetHintName_JoinsNamespaceContainingTypesNameAndSuffix(string? ns, string expected) =>
        _ = await Assert.That(GeneratedSource.GetHintName(Declaration(ns), "EfCore")).IsEqualTo(expected);

    [Test]
    [Arguments("Shop.Orders", "global::Shop.Orders.Outer.Inner.OrderId")]
    [Arguments(null, "global::Outer.Inner.OrderId")]
    public async Task GetTypeName_ReturnsGlobalQualifiedName(string? ns, string expected) =>
        _ = await Assert.That(GeneratedSource.GetTypeName(Declaration(ns))).IsEqualTo(expected);

    private static IdDeclaration Declaration(string? ns)
    {
        var location = new SourceLocation(string.Empty, default, default);
        return new IdDeclaration(
            ns,
            new EquatableArray<ContainingType>(
                [
                    new ContainingType("Outer", "class", Accessibility.Public, true, 0),
                    new ContainingType("Inner", "struct", Accessibility.Internal, true, 0),
                ]
            ),
            "OrderId",
            Accessibility.Public,
            "struct",
            true,
            false,
            0,
            "global::System.Guid",
            true,
            false,
            location,
            new EquatableArray<string>(ImmutableArray<string>.Empty),
            false,
            false,
            location,
            new EquatableArray<SourceLocation>(ImmutableArray<SourceLocation>.Empty),
            new EquatableArray<ExplicitIntegration>(ImmutableArray<ExplicitIntegration>.Empty)
        );
    }
}
