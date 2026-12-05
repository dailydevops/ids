namespace NetEvolve.Ids.Tests.Unit;

using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

internal static class GeneratorHarness
{
    private static readonly MetadataReference[] _references = [.. GetPlatformReferences()];

    public static CSharpCompilation CreateCompilation(
        string assemblyName,
        string source,
        IEnumerable<MetadataReference>? additionalReferences = null,
        CancellationToken cancellationToken = default
    ) =>
        CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken)],
            [.. _references, .. additionalReferences ?? []],
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable,
                generalDiagnosticOption: ReportDiagnostic.Error
            )
        );

    public static (Compilation Compilation, GeneratorDriver Driver) Run(
        CSharpCompilation compilation,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var driver = CSharpGeneratorDriver
            .Create(CreateGenerators())
            .RunGeneratorsAndUpdateCompilation(compilation, out var updated, out _, cancellationToken);
        return (updated, driver);
    }

    public static Assembly Load(Compilation compilation)
    {
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        return result.Success
            ? Assembly.Load(stream.ToArray())
            : throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
    }

    public static GeneratorDriver CreateTrackingDriver() =>
        CSharpGeneratorDriver.Create(
            CreateGenerators(),
            driverOptions: new GeneratorDriverOptions(
                IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true
            )
        );

    private static ISourceGenerator[] CreateGenerators() =>
        [
            .. Assembly
                .Load("NetEvolve.Ids")
                .GetTypes()
                .Where(type => typeof(IIncrementalGenerator).IsAssignableFrom(type))
                .Select(type =>
                    ((IIncrementalGenerator)Activator.CreateInstance(type, nonPublic: true)!).AsSourceGenerator()
                ),
        ];

    private static IEnumerable<MetadataReference> GetPlatformReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path) is "System.Runtime.dll" or "System.Private.CoreLib.dll")
            .Select(path => MetadataReference.CreateFromFile(path));
}
