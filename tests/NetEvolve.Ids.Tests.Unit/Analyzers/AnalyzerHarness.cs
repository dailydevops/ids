namespace NetEvolve.Ids.Tests.Unit.Analyzers;

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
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
        bool runGenerator = true,
        IReadOnlyDictionary<string, string>? globalOptions = null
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

        return await AnalyzeAsync(updated, cancellationToken, globalOptions);
    }

    /// <summary>Runs every analyzer of the generator assembly on the compilation.</summary>
    public static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        Compilation compilation,
        CancellationToken cancellationToken,
        IReadOnlyDictionary<string, string>? globalOptions = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = globalOptions is null ? null : new AnalyzerOptions([], new Options(globalOptions));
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
                .WithAnalyzers(analyzers, options, cancellationToken)
#else
                // Obsolete with a token in newer versions.
                .WithAnalyzers(analyzers, options)
#endif
                .GetAnalyzerDiagnosticsAsync(cancellationToken);
    }

    // The MSBuild properties a build makes visible to the compiler (`build_property.*`).
    private sealed class Options(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new Values(values);

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;

        private sealed class Values(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptions
        {
            public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value) =>
                values.TryGetValue(key, out value);
        }
    }
}
