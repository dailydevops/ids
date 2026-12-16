namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using NetEvolve.Ids.Builders;

internal static class GeneratorHarness
{
    private static readonly ConcurrentDictionary<string, MetadataReference> _fileReferences = new(
        StringComparer.Ordinal
    );

    private static readonly MetadataReference[] _references = [.. GetPlatformReferences()];

    // The detector finds an integration type in its home assembly by name, so a synthetic library that stands in
    // for one needs that name.
    private static readonly (string TypeName, string HomeAssembly)[] _homeAssemblies =
    [
        ("class ValueConverter", "Microsoft.EntityFrameworkCore"),
        ("class JsonConverter<", "System.Text.Json"),
        ("class TypeConverter", "System.ComponentModel.TypeConverter"),
        ("class OpenApiOptions", "Microsoft.AspNetCore.OpenApi"),
        ("class JsonSchemaGeneratorSettings", "NJsonSchema"),
        ("class SwaggerGenOptions", "Swashbuckle.AspNetCore.SwaggerGen"),
        ("class TypeHandler<", "Dapper"),
        ("interface IMessagePackFormatter<", "MessagePack"),
        ("interface IFieldCodec<", "Orleans.Serialization"),
        ("class JsonConverter ", "Newtonsoft.Json"),
        ("class LoggerConfiguration", "Serilog"),
    ];

    /// <summary>
    /// One <see cref="MetadataReference"/> per file for the whole run: it is immutable, and creating it again reads and
    /// parses the assembly every time.
    /// </summary>
    public static MetadataReference CreateFileReference(string path) =>
        _fileReferences.GetOrAdd(path, static p => MetadataReference.CreateFromFile(p));

    public static IEnumerable<MetadataReference> EfCoreReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path =>
            {
                var name = Path.GetFileName(path);
                return name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                    || name.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal)
                    || name
                        is "System.Linq.Expressions.dll"
                            or "System.Linq.dll"
                            or "System.Linq.Queryable.dll"
                            or "System.Collections.dll"
                            or "System.ComponentModel.dll"
                            or "System.ComponentModel.Primitives.dll"
                            or "System.ComponentModel.TypeConverter.dll"
                            or "System.ObjectModel.dll"
                            or "System.Data.Common.dll"
                            or "System.Console.dll"
                            or "System.Threading.Tasks.dll";
            })
            .Select(CreateFileReference);

    public static CompilationReference CreateReference(string source, CancellationToken cancellationToken = default) =>
        CreateReference(
            Array.Find(_homeAssemblies, entry => source.Contains(entry.TypeName, StringComparison.Ordinal)).HomeAssembly
                ?? Guid.NewGuid().ToString("N"),
            source,
            cancellationToken
        );

    public static CompilationReference CreateReference(
        string assemblyName,
        string source,
        CancellationToken cancellationToken = default
    ) => CreateCompilation(assemblyName, source, cancellationToken: cancellationToken).ToMetadataReference();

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
            CreateOptions(OutputKind.DynamicallyLinkedLibrary)
        );

    /// <summary>
    /// Warnings are errors, except the two version-binding warnings (CS1701, CS1702) that the SDK suppresses in every
    /// build by default: the references here are the test host's, and a package whose assembly version lags its
    /// dependency's (NJsonSchema against Namotion.Reflection) is not a defect of the generated code.
    /// </summary>
    public static CSharpCompilationOptions CreateOptions(OutputKind outputKind) =>
        new(
            outputKind,
            nullableContextOptions: NullableContextOptions.Enable,
            generalDiagnosticOption: ReportDiagnostic.Error,
            specificDiagnosticOptions:
            [
                new("CS1701", ReportDiagnostic.Suppress),
                new("CS1702", ReportDiagnostic.Suppress),
            ]
        );

    /// <summary>Runs the generators on the compilation and returns the updated compilation and the driver.</summary>
    /// <param name="compilation">The compilation to run on.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <param name="parseOptions">The options the generated files are parsed with; they have to name the language version of the compilation.</param>
    public static (Compilation Compilation, GeneratorDriver Driver) Run(
        CSharpCompilation compilation,
        CancellationToken cancellationToken,
        CSharpParseOptions? parseOptions = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var driver = CSharpGeneratorDriver
            .Create(CreateGenerators(), parseOptions: parseOptions)
            .RunGeneratorsAndUpdateCompilation(compilation, out var updated, out _, cancellationToken);
        return (RestoreNullableAnalysis(updated), driver);
    }

    /// <summary>
    /// The generated files skip the nullable flow analysis to save build time. The verification compile swaps the full
    /// <c>#nullable enable</c> back in, so the generated bodies keep their nullable check in the tests.
    /// </summary>
    private static Compilation RestoreNullableAnalysis(Compilation compilation)
    {
        foreach (var tree in compilation.SyntaxTrees)
        {
            var text = tree.ToString();
            if (text.StartsWith(GeneratedSource.Header, StringComparison.Ordinal))
            {
                var restored =
                    "// <auto-generated/>\n#pragma warning disable CS1591\n#nullable enable\n\n"
                    + text[GeneratedSource.Header.Length..];
                compilation = compilation.ReplaceSyntaxTree(tree, tree.WithChangedText(SourceText.From(restored)));
            }
        }

        return compilation;
    }

    /// <summary>
    /// Runs the generator on a domain project and emits it, as a build does for a referenced project: the requesting
    /// project sees the compiled assembly (metadata), not source.
    /// </summary>
    public static byte[] EmitDomain(
        string assemblyName,
        string source,
        IEnumerable<MetadataReference>? additionalReferences = null,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (updated, _) = Run(
            CreateCompilation(assemblyName, source, additionalReferences, cancellationToken),
            cancellationToken
        );
        using var stream = new MemoryStream();
        var result = updated.Emit(stream, cancellationToken: cancellationToken);
        return result.Success
            ? stream.ToArray()
            : throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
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
            .Select(CreateFileReference);
}
