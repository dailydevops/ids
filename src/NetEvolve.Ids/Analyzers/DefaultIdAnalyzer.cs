namespace NetEvolve.Ids.Analyzers;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using NetEvolve.Ids.Declarations;

/// <summary>
/// Warns when an ID is created without a value through <c>default(TId)</c>, the <see langword="default"/> literal or a
/// parameterless <c>new TId()</c>. <c>TId.Empty</c> is the explicit alternative; the ID type itself is exempt.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class DefaultIdAnalyzer : DiagnosticAnalyzer
{
    private const string IdAttributeMetadataName = "NetEvolve.Ids.IdAttribute`1";

    internal static readonly DiagnosticDescriptor DefaultId = new(
        "NEID0006",
        "ID must not be created without a value",
        "Use '{0}.Empty' instead of creating '{0}' without a value",
        "Usage",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: DeclarationDiagnostics.HelpLink("NEID0006")
    );

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [DefaultId];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            var attribute = start.Compilation.GetTypeByMetadataName(IdAttributeMetadataName);
            if (attribute is null)
            {
                return;
            }

            start.RegisterOperationAction(
                operation => Analyze(operation, attribute, isCreation: false),
                OperationKind.DefaultValue
            );
            start.RegisterOperationAction(
                operation => Analyze(operation, attribute, isCreation: true),
                OperationKind.ObjectCreation
            );
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol attribute, bool isCreation)
    {
        if (
            context.Operation.Type is not INamedTypeSymbol { TypeKind: TypeKind.Struct } type
            || (isCreation && !IsParameterless((IObjectCreationOperation)context.Operation))
            || IsComparisonOperand(context.Operation)
            || !HasIdAttribute(type, attribute)
        )
        {
            return;
        }

        for (
            var container = context.ContainingSymbol.ContainingType;
            container is not null;
            container = container.ContainingType
        )
        {
            if (SymbolEqualityComparer.Default.Equals(container, type))
            {
                return;
            }
        }

        context.ReportDiagnostic(Diagnostic.Create(DefaultId, context.Operation.Syntax.GetLocation(), type.Name));
    }

    // `id == default`, `default != id` and `id is [not] default` ask whether an ID is empty; they create nothing.
    private static bool IsComparisonOperand(IOperation operation)
    {
        if (operation.Kind != OperationKind.DefaultValue)
        {
            return false;
        }

        var parent = operation.Parent;
        while (parent is IConversionOperation { IsImplicit: true })
        {
            parent = parent.Parent;
        }

        return parent
            is IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals }
                or IConstantPatternOperation;
    }

    private static bool IsParameterless(IObjectCreationOperation creation) =>
        creation.Arguments.IsEmpty && (creation.Constructor is null || creation.Constructor.Parameters.IsEmpty);

    internal static bool HasIdAttribute(INamedTypeSymbol type, INamedTypeSymbol attribute)
    {
        foreach (var data in type.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(data.AttributeClass?.OriginalDefinition, attribute))
            {
                return true;
            }
        }

        return false;
    }
}
