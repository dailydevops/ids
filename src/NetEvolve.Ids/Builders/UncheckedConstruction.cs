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
    /// The private nested type of every ID with such a constructor. A referencing assembly sees no private constructor,
    /// but it does see this type; the number of type parameters is the number of <c>ValueTuple</c> parameters.
    /// </summary>
    internal const string MarkerType = "__Unchecked";

    /// <summary>
    /// The number of <c>ValueTuple</c> parameters of the constructor: one, or one more than the user declares.
    /// </summary>
    internal static int Markers(IdDeclaration declaration)
    {
        if (declaration.IsForeign)
        {
            return declaration.UncheckedMarkers;
        }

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

    internal static string MarkerDeclaration(IdDeclaration declaration) =>
        $"private static class {MarkerType}<{string.Join(", ", Enumerable.Range(0, Markers(declaration)).Select(static i => $"T{i}"))}> {{ }}";

    /// <summary>
    /// The expression that creates an ID from a value read from a database: the checked constructor for an ID without
    /// hooks, the private one otherwise. <paramref name="name"/> is the reference to the ID.
    /// </summary>
    internal static string Create(IdDeclaration declaration, string name, string value)
    {
        if (!declaration.HasHook)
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
        declaration is { HasHook: true, IsForeign: true }
            ? $"[global::System.Runtime.CompilerServices.UnsafeAccessor(global::System.Runtime.CompilerServices.UnsafeAccessorKind.Constructor)]\n{indent}private static extern {name} Unchecked({declaration.BackingType} value{Parameters(declaration)});\n\n{indent}"
            : string.Empty;

    private static string Repeat(string text, int count) => string.Concat(Enumerable.Repeat(text, count));
}
