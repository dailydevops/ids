namespace NetEvolve.Ids.Tests.Unit.Analyzers;

using System.Collections.Immutable;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using NetEvolve.Ids.Tests.Unit.Generator;

internal static class AnalyzerHarness
{
    /// <summary>A domain project that declares <c>OrderId</c>, referenced as a build does: as a compiled image.</summary>
    public static PortableExecutableReference EmitDomainReference(CancellationToken cancellationToken) =>
        MetadataReference.CreateFromImage(
            GeneratorHarness.EmitDomain(
                "Domain",
                "using NetEvolve.Ids;\n[Id<int>] public partial struct OrderId;\npublic struct Plain { }",
                cancellationToken: cancellationToken
            )
        );

    /// <summary>Runs the generator, then every analyzer of the generator assembly on the resulting compilation.</summary>
    public static async Task<ImmutableArray<Diagnostic>> RunAsync(
        string source,
        CancellationToken cancellationToken,
        IEnumerable<MetadataReference>? additionalReferences = null,
        bool runGenerator = true
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "AnalyzerTests",
            source,
            additionalReferences,
            cancellationToken
        );
        var updated = runGenerator ? GeneratorHarness.Run(compilation, cancellationToken).Compilation : compilation;

        return await AnalyzeAsync(updated, cancellationToken);
    }

    /// <summary>Runs every analyzer of the generator assembly on the compilation.</summary>
    public static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        Compilation compilation,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var analyzers = ImmutableArray.CreateRange(
            Assembly
                .Load("NetEvolve.Ids")
                .GetTypes()
                .Where(type => typeof(DiagnosticAnalyzer).IsAssignableFrom(type) && !type.IsAbstract)
                .Select(type => (DiagnosticAnalyzer)Activator.CreateInstance(type, nonPublic: true)!)
        );

        return analyzers.IsEmpty
            ? []
            : await compilation
                // The shared compilation escalates warnings to errors; the analyzer severity must stay visible.
                .WithOptions(compilation.Options.WithGeneralDiagnosticOption(ReportDiagnostic.Default))
#if ROSLYN4_4
                .WithAnalyzers(analyzers, options: null, cancellationToken)
#else
                // Obsolete with a token in newer versions.
                .WithAnalyzers(analyzers)
#endif
                .GetAnalyzerDiagnosticsAsync(cancellationToken);
    }
}
