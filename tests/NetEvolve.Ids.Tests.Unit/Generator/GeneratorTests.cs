namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Reflection;
using Microsoft.CodeAnalysis;

public class GeneratorTests
{
    [Test]
    public async Task Generator_IsBuiltAgainstRoslynVariant_OfTargetFramework()
    {
        // net10.0 runs the tests against the Roslyn 5.0 variant, net11.0 against the Roslyn 5.6 variant, unless the
        // project names another one with the RoslynTestVariant property.
        var requested = typeof(GeneratorTests)
            .Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .SingleOrDefault(attribute => attribute.Key == "RoslynTestVariant")
            ?.Value;
        var expected = requested?.Replace('_', '.') ?? (Environment.Version.Major == 10 ? "5.0" : "5.6");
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
}
