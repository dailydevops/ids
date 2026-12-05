namespace NetEvolve.Ids.Tests.Unit;

using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public class GeneratorTests
{
    [Test]
    public async Task Generator_IsBuiltAgainstRoslynVariant_OfTargetFramework()
    {
        // net10.0 runs the tests against the Roslyn 5.0 variant, net11.0 against the Roslyn 5.6 variant.
        var expected = Environment.Version.Major == 10 ? "5.0" : "5.6";
        var reference = Assembly
            .Load("NetEvolve.Ids")
            .GetReferencedAssemblies()
            .Single(assembly => assembly.Name == "Microsoft.CodeAnalysis")
            .Version!;

        _ = await Assert.That(reference.ToString(2)).IsEqualTo(expected);
        _ = await Assert
            .That(typeof(IIncrementalGenerator).Assembly.GetName().Version!.ToString(2))
            .IsEqualTo(expected);
    }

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
        _ = await Verify(driver);
    }
}
