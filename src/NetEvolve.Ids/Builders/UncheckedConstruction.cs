namespace NetEvolve.Ids.Builders;

using NetEvolve.Ids.Declarations;

/// <summary>
/// The path that stores a value without running the hooks of the ID, for database reads: a private constructor with
/// <see cref="ValueTuple"/> as second parameter, a type no constructor of a user takes.
/// </summary>
internal static class UncheckedConstruction
{
    private const string Marker = "global::System.ValueTuple";

    /// <summary>
    /// The number of <c>ValueTuple</c> parameters of the constructor: one, or one more than the user declares.
    /// </summary>
    // ponytail: a referenced assembly shows no private constructor of the user, so a foreign ID assumes one marker.
    internal static int Markers(IdDeclaration declaration)
    {
        var markers = 1;
        while (IsDeclared(declaration, markers))
        {
            markers++;
        }

        return markers;
    }

    private static bool IsDeclared(IdDeclaration declaration, int markers) =>
        declaration.DeclaredMembers.AsImmutableArray() is { IsDefaultOrEmpty: false } members
        && members.Contains($"M:.ctor({declaration.BackingType}{Repeat($",{Marker}", markers)})");

    internal static string Parameters(IdDeclaration declaration) =>
        string.Concat(Enumerable.Range(0, Markers(declaration)).Select(static i => $", {Marker} unused{i}"));

    /// <summary>
    /// The expression that creates an ID from a value read from a database: the checked constructor for an ID without
    /// hooks, the private one otherwise. <paramref name="name"/> is the reference to the ID.
    /// </summary>
    internal static string Create(IdDeclaration declaration, string name, string value)
    {
        if (!declaration.HasNormalizeInput)
        {
            return $"new {name}({value})";
        }

        var arguments = Repeat($", default({Marker})", Markers(declaration));
        return declaration.IsForeign ? $"Unchecked({value}{arguments})" : $"new {name}({value}{arguments})";
    }

    /// <summary>
    /// The member a type outside the ID needs for <see cref="Create"/>: the accessor of the private constructor of a
    /// foreign ID. Empty otherwise, else followed by a blank line.
    /// </summary>
    internal static string Accessor(IdDeclaration declaration, string name, string indent) =>
        declaration is { HasNormalizeInput: true, IsForeign: true }
            ? $"[global::System.Runtime.CompilerServices.UnsafeAccessor(global::System.Runtime.CompilerServices.UnsafeAccessorKind.Constructor)]\n{indent}private static extern {name} Unchecked({declaration.BackingType} value{Parameters(declaration)});\n\n{indent}"
            : string.Empty;

    private static string Repeat(string text, int count) => string.Concat(Enumerable.Repeat(text, count));
}
