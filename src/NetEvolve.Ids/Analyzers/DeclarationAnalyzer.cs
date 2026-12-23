namespace NetEvolve.Ids.Analyzers;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Integration;

/// <summary>Reports <c>[IdSupport…]</c> attributes that are redundant (NEID0008).</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class DeclarationAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(DeclarationDiagnostics.RedundantIntegrationAttribute);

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
        if (!DeclarationRules.IsValid(declaration))
        {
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
}
