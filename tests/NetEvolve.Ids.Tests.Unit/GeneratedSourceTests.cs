namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis;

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
}
