namespace NetEvolve.Ids.Declarations;

using Microsoft.CodeAnalysis;

/// <summary>
/// The static methods of an ID that the generated code calls. They are found by name and signature; a method with the name
/// of a hook and another signature is ignored (NEID0013).
/// </summary>
internal static class Hooks
{
    internal const string NormalizeInput = "NormalizeInput";

    internal const string Validate = "Validate";

    /// <summary>
    /// Every hook: its name, and the type it returns, <see langword="null"/> for the backing type. Its one parameter has
    /// the backing type.
    /// </summary>
    internal static readonly (string Name, string? Returns)[] All = [(NormalizeInput, null), (Validate, "string?")];

    /// <summary>Whether the method is <c>static R Name(T)</c> with the types of the hook.</summary>
    internal static bool Matches(IMethodSymbol method, ITypeSymbol backing, string? returns) =>
        method is { IsStatic: true, Arity: 0, ReturnsByRef: false, ReturnsByRefReadonly: false, Parameters.Length: 1 }
        && method.Parameters[0].RefKind == RefKind.None
        && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, backing)
        // Validate returns a string, annotated or not: null means valid.
        && (returns is null ? Returns(method, backing) : method.ReturnType.SpecialType == SpecialType.System_String);

    // A string? result would put null into the ID.
    private static bool Returns(IMethodSymbol method, ITypeSymbol backing) =>
        SymbolEqualityComparer.Default.Equals(method.ReturnType, backing)
        && !(backing.IsReferenceType && method.ReturnNullableAnnotation == NullableAnnotation.Annotated);

    /// <summary>Whether the type declares the hook <paramref name="name"/> with the right signature.</summary>
    // No LINQ: this runs for every ID, and most have no hook.
    internal static bool Has(INamedTypeSymbol type, ITypeSymbol backing, string name)
    {
        var members = type.GetMembers(name);
        if (members.IsEmpty)
        {
            return false;
        }

        var returns = name == Validate ? "string?" : null;
        return members.OfType<IMethodSymbol>().Any(method => Matches(method, backing, returns));
    }
}
