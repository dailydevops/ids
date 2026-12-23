namespace NetEvolve.Ids.Analyzers;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Integration;

/// <summary>
/// Reports redundant integration attributes and marks the declarations a code fix exists for.
/// </summary>
/// <remarks>
/// The declaration rules themselves stay generator diagnostics: a command line build drops every analyzer diagnostic
/// when the compilation has a declaration error, and an invalid ID easily causes one (CS0315 for a missing interface,
/// CS0592, CS0579). Because a code fix needs a diagnostic inside the source, <see cref="CodeFixAvailable"/> marks the
/// place; it is hidden, so it is not a second message.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class DeclarationAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The property of <see cref="CodeFixAvailable"/> that names the broken rule.</summary>
    internal const string RuleProperty = "Rule";

    internal static readonly DiagnosticDescriptor CodeFixAvailable = new(
        "NEIDFIX",
        "A code fix is available for this ID declaration",
        "A code fix is available for {0}",
        "Usage",
        DiagnosticSeverity.Hidden,
        isEnabledByDefault: true,
        // A bulk severity setting of the consumer must not turn it into a second message.
        customTags: WellKnownDiagnosticTags.NotConfigurable
    );

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(DeclarationDiagnostics.RedundantIntegrationAttribute, CodeFixAvailable);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        // The generator reads attributed types in generated files too, so the analyzer does the same.
        context.ConfigureGeneratedCodeAnalysis(
            GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics
        );
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            var compilation = start.Compilation;
            var cancellationToken = start.CancellationToken;
            // Only needed where an IdSupport attribute exists; PublicationOnly so that a cancellation is not cached.
            var settings = new Lazy<IntegrationSettings>(
                () => IntegrationDetector.Detect(compilation, cancellationToken),
                LazyThreadSafetyMode.PublicationOnly
            );
            start.RegisterSymbolAction(symbol => AnalyzeType(symbol, settings), SymbolKind.NamedType);
            start.RegisterSyntaxNodeAction(node => AnalyzeAttribute(node, settings), SyntaxKind.Attribute);
        });
    }

    private static void AnalyzeType(SymbolAnalysisContext context, Lazy<IntegrationSettings> settings)
    {
        var symbol = (INamedTypeSymbol)context.Symbol;
        INamedTypeSymbol? idAttribute = null;
        foreach (var data in symbol.GetAttributes())
        {
            if (
                data.AttributeClass is { } attributeClass
                && IdDeclarationFactory.IsIdAttribute(attributeClass, symbol.ContainingAssembly)
            )
            {
                idAttribute = attributeClass.OriginalDefinition;
                break;
            }
        }

        if (idAttribute is null)
        {
            return;
        }

        var cancellationToken = context.CancellationToken;
        var attributes = IdDeclarationFactory.Scan(symbol, idAttribute);
        // The part with the first Id attribute is the one the generator reports at.
        if (
            attributes.First.ApplicationSyntaxReference?.GetSyntax(cancellationToken)
            is not { Parent.Parent: TypeDeclarationSyntax type }
        )
        {
            return;
        }

        var declaration = IdDeclarationFactory.Build(symbol, attributes, cancellationToken);
        var violations = DeclarationRules.Check(declaration);
        if (!violations.IsEmpty)
        {
            foreach (var violation in violations)
            {
                if (!HasCodeFix(violation.Descriptor))
                {
                    continue;
                }

                var location =
                    violation.Site == DeclarationRules.Site.Duplicate
                        ? attributes.Duplicates![violation.Index].GetSyntax(cancellationToken).GetLocation()
                        : type.Identifier.GetLocation();
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        CodeFixAvailable,
                        location,
                        ImmutableDictionary<string, string?>.Empty.Add(RuleProperty, violation.Descriptor.Id),
                        violation.Descriptor.Id
                    )
                );
            }

            return;
        }

        // Only otherwise valid IDs get follow-up diagnostics about their IdSupport attributes.
        if (attributes.ExplicitIntegrations is not { } requests)
        {
            return;
        }

        foreach (var (integration, reference) in requests)
        {
            var current = settings.Value;
            if (current.Enabled.HasFlag(integration) || current.IsRequestedByAssembly(integration))
            {
                ReportRedundant(
                    context.ReportDiagnostic,
                    current,
                    integration,
                    reference.GetSyntax(cancellationToken),
                    $"type '{declaration.Name}'"
                );
            }
        }
    }

    // The assembly-level requests: redundant when auto generation covers them.
    private static void AnalyzeAttribute(SyntaxNodeAnalysisContext context, Lazy<IntegrationSettings> settings)
    {
        var attribute = (AttributeSyntax)context.Node;
        if (
            attribute.Parent is AttributeListSyntax { Target.Identifier: var target }
            && target.IsKind(SyntaxKind.AssemblyKeyword)
            && context.SemanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol
                is IMethodSymbol constructor
            && IdDeclarationFactory.TryGetIntegration(constructor.ContainingType, 0, out var integration)
            && settings.Value.Enabled.HasFlag(integration)
        )
        {
            ReportRedundant(context.ReportDiagnostic, settings.Value, integration, attribute, "assembly");
        }
    }

    // A missing library is NEID0009, which the generator reports instead.
    private static void ReportRedundant(
        Action<Diagnostic> report,
        IntegrationSettings settings,
        Integrations integration,
        SyntaxNode attribute,
        string name
    )
    {
        if (settings.Detected.HasFlag(integration))
        {
            report(
                Diagnostic.Create(
                    DeclarationDiagnostics.RedundantIntegrationAttribute,
                    attribute.GetLocation(),
                    name,
                    integration
                )
            );
        }
    }

    private static bool HasCodeFix(DiagnosticDescriptor rule) =>
        rule == DeclarationDiagnostics.NotPartial
        || rule == DeclarationDiagnostics.NotPlainStruct
        || rule == DeclarationDiagnostics.ContainingTypeNotPartial
        || rule == DeclarationDiagnostics.DuplicateAttribute;
}
