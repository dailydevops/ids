namespace NetEvolve.Ids.Declarations;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

/// <summary>
/// The single definition of when an <c>[Id&lt;T&gt;]</c> declaration is valid. The diagnostics are reported from the
/// violations and <see cref="IsValid"/> is derived from them, so the two cannot drift apart.
/// </summary>
internal static class DeclarationRules
{
    /// <summary>Where a violation is reported.</summary>
    internal enum Site
    {
        Identifier,
        BackingType,
        Duplicate,
    }

    /// <summary>A broken rule: the descriptor, where it is reported and its message arguments.</summary>
    /// <param name="Descriptor">The broken rule.</param>
    /// <param name="Site">Where it is reported.</param>
    /// <param name="Index">The index of the duplicate attribute for <see cref="Site.Duplicate"/>.</param>
    /// <param name="Args">The message arguments.</param>
    internal readonly record struct Violation(DiagnosticDescriptor Descriptor, Site Site, int Index, object[] Args);

    /// <summary>Every descriptor <see cref="Check"/> can report.</summary>
    internal static ImmutableArray<DiagnosticDescriptor> Descriptors { get; } =
        ImmutableArray.Create(
            DeclarationDiagnostics.NotPartial,
            DeclarationDiagnostics.NotPlainStruct,
            DeclarationDiagnostics.GenericType,
            DeclarationDiagnostics.ContainingTypeNotPartial,
            DeclarationDiagnostics.DuplicateAttribute,
            DeclarationDiagnostics.NotPublicOrInternal,
            DeclarationDiagnostics.UnsupportedBackingType
        );

    /// <summary>Whether the declaration breaks no rule, so source is generated for it.</summary>
    internal static bool IsValid(IdDeclaration declaration) => Check(declaration).IsEmpty;

    /// <summary>The rules the declaration breaks. Nothing is allocated for a valid declaration.</summary>
    internal static ImmutableArray<Violation> Check(IdDeclaration declaration)
    {
        List<Violation>? violations = null;

        void Add(DiagnosticDescriptor descriptor, Site site, int index, params object[] args) =>
            (violations ??= []).Add(new Violation(descriptor, site, index, args));

        if (declaration.Keyword != "struct" || declaration.IsRefLike)
        {
            Add(
                DeclarationDiagnostics.NotPlainStruct,
                Site.Identifier,
                0,
                declaration.Name,
                declaration.IsRefLike ? $"ref {declaration.Keyword}" : declaration.Keyword
            );
        }
        else if (!declaration.IsPartial)
        {
            Add(DeclarationDiagnostics.NotPartial, Site.Identifier, 0, declaration.Name);
        }

        var containingTypes = declaration.ContainingTypes.AsImmutableArray();
        if (declaration.TypeParameterCount > 0 || containingTypes.Any(static t => t.TypeParameterCount > 0))
        {
            Add(DeclarationDiagnostics.GenericType, Site.Identifier, 0, declaration.Name);
        }

        foreach (var containingType in containingTypes.Where(static t => !t.IsPartial))
        {
            Add(
                DeclarationDiagnostics.ContainingTypeNotPartial,
                Site.Identifier,
                0,
                declaration.Name,
                containingType.Name
            );
        }

        var narrowest = GetEffectiveAccessibility(declaration);
        if (narrowest is not (Accessibility.Public or Accessibility.Internal))
        {
            Add(DeclarationDiagnostics.NotPublicOrInternal, Site.Identifier, 0, declaration.Name, Describe(narrowest));
        }

        if (declaration.HasUnsupportedBackingType)
        {
            Add(
                DeclarationDiagnostics.UnsupportedBackingType,
                Site.BackingType,
                0,
                declaration.BackingType.Replace("global::", string.Empty)
            );
        }

        for (var index = 0; index < declaration.DuplicateAttributeLocations.AsImmutableArray().Length; index++)
        {
            Add(DeclarationDiagnostics.DuplicateAttribute, Site.Duplicate, index, declaration.Name);
        }

        return violations is null ? ImmutableArray<Violation>.Empty : violations.ToImmutableArray();
    }

    /// <summary>The narrowest accessibility along the declaration and its containing types.</summary>
    internal static Accessibility GetEffectiveAccessibility(IdDeclaration declaration)
    {
        var narrowest = declaration.Accessibility;
        foreach (var containingType in declaration.ContainingTypes.AsImmutableArray())
        {
            if (containingType.Accessibility is not (Accessibility.Public or Accessibility.Internal))
            {
                narrowest = containingType.Accessibility;
            }
        }

        return narrowest;
    }

    private static string Describe(Accessibility accessibility) =>
        accessibility switch
        {
            Accessibility.ProtectedOrInternal => "protected internal",
            Accessibility.ProtectedAndInternal => "private protected",
            Accessibility.Protected => "protected",
            _ => "private",
        };
}
