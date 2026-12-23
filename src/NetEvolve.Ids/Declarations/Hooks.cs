namespace NetEvolve.Ids.Declarations;

using Microsoft.CodeAnalysis;

/// <summary>
/// The static methods of an ID that the generated code calls. They are found by name and signature; a method with the name
/// of a hook and another signature is ignored (NEID0013).
/// </summary>
internal static class Hooks
{
    internal const string NormalizeInput = "NormalizeInput";

    /// <summary>
    /// Every hook: its name, and the type it returns, <see langword="null"/> for the backing type. Its one parameter has
    /// the backing type.
    /// </summary>
    internal static readonly (string Name, string? Returns)[] All = [(NormalizeInput, null)];

    /// <summary>Whether the method is <c>static R Name(T)</c> with the types of the hook.</summary>
    internal static bool Matches(IMethodSymbol method, ITypeSymbol backing, string? returns) =>
        method is { IsStatic: true, Arity: 0, ReturnsByRef: false, ReturnsByRefReadonly: false, Parameters.Length: 1 }
        && method.Parameters[0].RefKind == RefKind.None
        && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, backing)
        && (returns is null ? Returns(method, backing) : method.ReturnType.ToDisplayString() == returns);

    // A string? result would put null into the ID.
    private static bool Returns(IMethodSymbol method, ITypeSymbol backing) =>
        SymbolEqualityComparer.Default.Equals(method.ReturnType, backing)
        && !(backing.IsReferenceType && method.ReturnNullableAnnotation == NullableAnnotation.Annotated);

    /// <summary>Whether the type declares <see cref="NormalizeInput"/> with the right signature.</summary>
    internal static bool HasNormalizeInput(INamedTypeSymbol type, ITypeSymbol backing) =>
        type.GetMembers(NormalizeInput).OfType<IMethodSymbol>().Any(method => Matches(method, backing, null));
}
