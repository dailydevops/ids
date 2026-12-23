namespace NetEvolve.Ids.Tests.Unit.CodeFixes;

using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using NetEvolve.Ids.Tests.Unit.Analyzers;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>Runs the code fix providers of the generator assembly on a project in an <see cref="AdhocWorkspace"/>.</summary>
internal static class CodeFixHarness
{
    // Only the source of the empty solutions; lives as long as the test run.
    private static readonly AdhocWorkspace _workspace = new();

    public static ImmutableArray<CodeFixProvider> Providers { get; } =
        ImmutableArray.CreateRange(
            Assembly
                .Load("NetEvolve.Ids")
                .GetTypes()
                .Where(type => typeof(CodeFixProvider).IsAssignableFrom(type) && !type.IsAbstract)
                .Select(type => (CodeFixProvider)Activator.CreateInstance(type, nonPublic: true)!)
        );

    /// <summary>The refactorings offered with the cursor on the first occurrence of <paramref name="text"/>.</summary>
    public static async Task<List<CodeAction>> GetRefactoringsAsync(
        Solution solution,
        string text,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document = solution.Projects.Single().Documents.First();
        var source = await document.GetTextAsync(cancellationToken);
        var span = new TextSpan(source.ToString().IndexOf(text, StringComparison.Ordinal), 0);
        var actions = new List<CodeAction>();
        foreach (
            var type in Assembly
                .Load("NetEvolve.Ids")
                .GetTypes()
                .Where(type => typeof(CodeRefactoringProvider).IsAssignableFrom(type) && !type.IsAbstract)
        )
        {
            var provider = (CodeRefactoringProvider)Activator.CreateInstance(type, nonPublic: true)!;
            await provider.ComputeRefactoringsAsync(
                new CodeRefactoringContext(document, span, actions.Add, cancellationToken)
            );
        }

        return actions;
    }

    public static Solution CreateSolution(IEnumerable<MetadataReference>? references, params string[] sources)
    {
        var template = GeneratorHarness.CreateCompilation("Template", string.Empty, references);
        var id = ProjectId.CreateNewId();
        var solution = _workspace
            .CurrentSolution.AddProject(id, "Fixes", "Fixes", LanguageNames.CSharp)
            .WithProjectMetadataReferences(id, template.References.DistinctBy(r => r.Display))
            .WithProjectCompilationOptions(id, template.Options);

        for (var i = 0; i < sources.Length; i++)
        {
            solution = solution.AddDocument(
                DocumentId.CreateNewId(id),
                $"File{i}.cs",
                SourceText.From(sources[i].ReplaceLineEndings("\n")),
                filePath: $"/File{i}.cs"
            );
        }

        return solution;
    }

    public static async Task<string[]> GetSourcesAsync(Solution solution, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var documents = solution.Projects.Single().Documents.OrderBy(d => d.Name, StringComparer.Ordinal);
        var texts = await Task.WhenAll(documents.Select(d => d.GetTextAsync(cancellationToken)));
        return [.. texts.Select(t => t.ToString().ReplaceLineEndings("\n"))];
    }

    /// <summary>The diagnostics of the compiler, the generator and the analyzers.</summary>
    public static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(
        Solution solution,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = (CSharpCompilation)(await solution.Projects.Single().GetCompilationAsync(cancellationToken))!;
        var parseOptions = (CSharpParseOptions)compilation.SyntaxTrees[0].Options;
        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken, parseOptions);

        return
        [
            .. updated.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error),
            .. driver.GetRunResult().Diagnostics,
            .. await AnalyzerHarness.AnalyzeAsync(updated, cancellationToken),
        ];
    }

    /// <summary>The actions offered for the diagnostic.</summary>
    public static async Task<List<(CodeFixProvider Provider, CodeAction Action)>> GetActionsAsync(
        Solution solution,
        Diagnostic diagnostic,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var actions = new List<(CodeFixProvider, CodeAction)>();
        var path = diagnostic.Location.GetLineSpan().Path;
        var document = solution.Projects.Single().Documents.Single(d => d.FilePath == path);
        // A generator diagnostic has no syntax tree; an IDE puts it onto the tree of the document.
        if (!diagnostic.Location.IsInSource)
        {
            var tree = (await document.GetSyntaxTreeAsync(cancellationToken))!;
            diagnostic = Diagnostic.Create(
                diagnostic.Descriptor,
                Location.Create(tree, diagnostic.Location.SourceSpan),
                diagnostic.GetMessage(CultureInfo.InvariantCulture)
            );
        }

        foreach (var provider in Providers.Where(p => p.FixableDiagnosticIds.Contains(diagnostic.Id)))
        {
            await provider.RegisterCodeFixesAsync(
                new CodeFixContext(
                    document,
                    diagnostic,
                    (action, _) => actions.Add((provider, action)),
                    cancellationToken
                )
            );
        }

        return actions;
    }

    /// <summary>Applies the fix of the first diagnostic with the ID, in source order.</summary>
    public static async Task<Solution> FixAsync(Solution solution, string id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var diagnostic = First(await GetDiagnosticsAsync(solution, cancellationToken), id);
        var (_, action) = (await GetActionsAsync(solution, diagnostic, cancellationToken)).Single();
        return await ApplyAsync(action, cancellationToken);
    }

    public static async Task<Solution> FixAllAsync(Solution solution, string id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var diagnostics = await GetDiagnosticsAsync(solution, cancellationToken);
        var diagnostic = First(diagnostics, id);
        var (provider, action) = (await GetActionsAsync(solution, diagnostic, cancellationToken)).Single();
        var path = diagnostic.Location.GetLineSpan().Path;
        var context = new FixAllContext(
            solution.Projects.Single().Documents.Single(d => d.FilePath == path),
            provider,
            FixAllScope.Solution,
            action.EquivalenceKey!,
            [diagnostic.Id],
            new Provider([.. diagnostics.Where(d => d.Id == diagnostic.Id)]),
            cancellationToken
        );
        var fixAll = await provider.GetFixAllProvider()!.GetFixAsync(context);
        return await ApplyAsync(fixAll!, cancellationToken);
    }

    /// <summary>The rule ID a diagnostic stands for: its own, or the one the hidden helper names.</summary>
    private static string Rule(Diagnostic diagnostic) =>
        diagnostic.Properties.TryGetValue("Rule", out var rule) ? rule! : diagnostic.Id;

    // Like an IDE: the diagnostic of the analyzer (the hidden helper for a generator rule) wins, it is in the source.
    private static Diagnostic First(ImmutableArray<Diagnostic> diagnostics, string id) =>
        diagnostics
            .Where(d => Rule(d) == id)
            .OrderByDescending(d => d.Location.IsInSource)
            .ThenBy(d => d.Location.GetLineSpan().Path, StringComparer.Ordinal)
            .ThenBy(d => d.Location.SourceSpan.Start)
            .First();

    public static async Task<Solution> ApplyAsync(CodeAction action, CancellationToken cancellationToken) =>
        (await action.GetOperationsAsync(cancellationToken)).OfType<ApplyChangesOperation>().Single().ChangedSolution;

    private sealed class Provider(ImmutableArray<Diagnostic> diagnostics) : FixAllContext.DiagnosticProvider
    {
        public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(
            Project project,
            CancellationToken cancellationToken
        ) => Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);

        public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(
            Document document,
            CancellationToken cancellationToken
        ) => Task.FromResult(diagnostics.Where(d => d.Location.GetLineSpan().Path == document.FilePath));

        public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(
            Project project,
            CancellationToken cancellationToken
        ) => Task.FromResult(Enumerable.Empty<Diagnostic>());
    }
}
