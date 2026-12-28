namespace NetEvolve.Ids.Analyzers;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using NetEvolve.Ids.Declarations;

/// <summary>
/// Reports an ID that is created inside an expression tree passed to a LINQ operator on an EF Core
/// <c>DbSet&lt;T&gt;</c> query, through <c>new TId(value)</c> or a conversion operator such as <c>(TId)value</c>.
/// EF Core evaluates the creation for every query; a captured variable avoids that.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class EfCoreQueryIdCreationAnalyzer : DiagnosticAnalyzer
{
    private const string DbSetMetadataName = "Microsoft.EntityFrameworkCore.DbSet`1";
    private const string ExpressionMetadataName = "System.Linq.Expressions.Expression`1";

    internal static readonly DiagnosticDescriptor IdCreatedInQuery = new(
        "NEID0011",
        "ID is created inside an EF Core query",
        "Create the '{0}' outside the query and use the variable",
        "Usage",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        helpLinkUri: DeclarationDiagnostics.HelpLink("NEID0011")
    );

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(IdCreatedInQuery);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            var dbSet = start.Compilation.GetTypeByMetadataName(DbSetMetadataName);
            var expression = start.Compilation.GetTypeByMetadataName(ExpressionMetadataName);
            if (dbSet is null || expression is null)
            {
                return;
            }

            start.RegisterOperationAction(operation => Analyze(operation, dbSet, expression), OperationKind.Invocation);
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol dbSet, INamedTypeSymbol expression)
    {
        var invocation = (IInvocationOperation)context.Operation;
        if (
            !HasExpressionParameter(invocation.TargetMethod, expression)
            || !IsDbSetQuery(invocation, dbSet)
            || IsInsideDbSetQuery(invocation, dbSet, expression)
        )
        {
            return;
        }

        foreach (var argument in invocation.Arguments)
        {
            if (!IsExpression(argument, expression))
            {
                continue;
            }

            foreach (var operation in argument.Value.Descendants())
            {
                if (GetCreatedId(operation) is { } type)
                {
                    context.ReportDiagnostic(
                        Diagnostic.Create(IdCreatedInQuery, operation.Syntax.GetLocation(), type.Name)
                    );
                }
            }
        }
    }

    private static bool IsExpression(IArgumentOperation argument, INamedTypeSymbol expression) =>
        IsExpression(argument.Parameter, expression);

    // The outer query reports every creation in its expression trees, those of the nested queries included.
    private static bool IsInsideDbSetQuery(IOperation operation, INamedTypeSymbol dbSet, INamedTypeSymbol expression)
    {
        for (var current = operation; current.Parent is { } parent; current = parent)
        {
            if (
                current is IArgumentOperation argument
                && parent is IInvocationOperation outer
                && IsExpression(argument, expression)
                && IsDbSetQuery(outer, dbSet)
            )
            {
                return true;
            }
        }

        return false;
    }

    // ponytail: follows the call chain from the DbSet only; an IQueryable held in a local or parameter is not
    // traced, add a data-flow walk if that gap matters.
    private static bool IsDbSetQuery(IInvocationOperation invocation, INamedTypeSymbol dbSet)
    {
        IOperation? source = invocation;
        while (source is not null)
        {
            source = Unwrap(source);
            for (var type = source.Type; type is not null; type = type.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, dbSet))
                {
                    return true;
                }
            }

            source = source is IInvocationOperation call
                ? call.Instance ?? (call.Arguments.IsEmpty ? null : call.Arguments[0].Value)
                : null;
        }

        return false;
    }

    // A diagnostic needs an Expression<T> argument, and this check is cheaper than the walk along the call chain.
    internal static bool HasExpressionParameter(IMethodSymbol method, INamedTypeSymbol expression)
    {
        foreach (var parameter in method.Parameters)
        {
            if (IsExpression(parameter, expression))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsExpression(IParameterSymbol? parameter, INamedTypeSymbol expression) =>
        SymbolEqualityComparer.Default.Equals((parameter?.Type as INamedTypeSymbol)?.OriginalDefinition, expression);

    private static IOperation Unwrap(IOperation operation)
    {
        while (operation is IConversionOperation { IsImplicit: true } conversion)
        {
            operation = conversion.Operand;
        }

        return operation;
    }

    private static INamedTypeSymbol? GetCreatedId(IOperation operation) =>
        operation switch
        {
            IObjectCreationOperation { Arguments.IsEmpty: false, Type: INamedTypeSymbol type }
                when DefaultIdAnalyzer.HasIdAttribute(type) => type,
            IConversionOperation { OperatorMethod: not null, Type: INamedTypeSymbol type }
                when DefaultIdAnalyzer.HasIdAttribute(type) => type,
            _ => null,
        };
}
