namespace NetEvolve.Ids.Tests.Unit;

using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public class GeneratorTests
{
    [Test]
    public async Task Generator_WithoutMarkedTypes_GeneratesNothing(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var generators = Assembly
            .Load("NetEvolve.Ids")
            .GetTypes()
            .Where(type => typeof(IIncrementalGenerator).IsAssignableFrom(type))
            .Select(type =>
                ((IIncrementalGenerator)Activator.CreateInstance(type, nonPublic: true)!).AsSourceGenerator()
            )
            .ToArray();
        var compilation = CSharpCompilation.Create(
            "Synthetic",
            [CSharpSyntaxTree.ParseText("public partial struct OrderId;", cancellationToken: cancellationToken)]
        );

        var driver = CSharpGeneratorDriver.Create(generators).RunGenerators(compilation, cancellationToken);

        _ = await Assert.That(generators).Count().IsEqualTo(1);
        _ = await Verify(driver).ToTask().ConfigureAwait(false);
    }
}
