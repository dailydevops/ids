namespace NetEvolve.Ids.Declarations;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Infrastructure;
using NetEvolve.Ids.Integration;

/// <summary>
/// Value-equatable description of one <c>[Id&lt;T&gt;]</c> declaration. It holds no symbol, syntax node or
/// compilation reference, so the incremental pipeline can compare it between runs.
/// </summary>
/// <param name="Namespace">Containing namespace, <see langword="null"/> for the global namespace.</param>
/// <param name="ContainingTypes">Enclosing types, outermost first.</param>
/// <param name="Name">Name of the declared type.</param>
/// <param name="Accessibility">Declared accessibility of the type.</param>
/// <param name="Keyword">Declaration keyword, for example <see langword="struct"/>, <see langword="record struct"/> or <see langword="class"/>.</param>
/// <param name="IsPartial">Whether any part of the declaration carries the <see langword="partial"/> modifier.</param>
/// <param name="IsRefLike">Whether the type is a <c>ref struct</c>.</param>
/// <param name="TypeParameterCount">Number of type parameters, zero for a non-generic type.</param>
/// <param name="BackingType">Fully qualified display string of the attribute's type argument.</param>
/// <param name="BackingIsSupported">Whether the backing type is one of the supported types (or unresolved, which the compiler reports).</param>
/// <param name="BackingIsUlid">Whether the backing type is <c>ByteAether.Ulid.Ulid</c> from the <c>ByteAether.Ulid</c> assembly.</param>
/// <param name="BackingTypeLocation">Location of the type argument of the attribute.</param>
/// <param name="DeclaredMembers">Signature keys of the members the user declared explicitly, without compiler-generated ones: <c>M:name(parameter types)</c> for methods, constructors and operators, <c>N:name</c> for everything else.</param>
/// <param name="HasJsonConverterAttribute">Whether any part of the declaration already carries <c>[JsonConverter]</c>.</param>
/// <param name="HasTypeConverterAttribute">Whether any part of the declaration already carries <c>[TypeConverter]</c>.</param>
/// <param name="Location">Location of the type identifier.</param>
/// <param name="DuplicateAttributeLocations">Locations of every further <c>[Id&lt;T&gt;]</c> after the first on the same type.</param>
/// <param name="ExplicitIntegrations">Integrations requested through <c>[IdSupport…]</c> attributes.</param>
/// <param name="HasMessagePackFormatterAttribute">Whether any part of the declaration already carries <c>[MessagePackFormatter]</c>.</param>
/// <param name="HasOrleansSerializerAttribute">Whether any part of the declaration already carries <c>[GenerateSerializer]</c> of Orleans.</param>
/// <param name="HasNewtonsoftJsonConverterAttribute">Whether any part of the declaration already carries <c>[JsonConverter]</c> of Newtonsoft.Json.</param>
/// <param name="HasGeneratedCodeAttribute">Whether any part of the declaration already carries <c>[GeneratedCode]</c>, so the generated part does not repeat it.</param>
/// <param name="HasExcludeFromCodeCoverageAttribute">Whether any part of the declaration already carries <c>[ExcludeFromCodeCoverage]</c>, so the generated part does not repeat it.</param>
/// <param name="HasNormalizeInput">Whether the ID has a <c>NormalizeInput</c> method, so the constructor calls it.</param>
/// <param name="Instances">The <c>[IdInstance]</c> attributes, valid or not.</param>
/// <param name="IsForeign">Whether the ID is declared in a referenced assembly and its integrations are requested through <c>[assembly: IdSupport…&lt;T&gt;]</c>. Its integration types are then emitted as non-nested types.</param>
/// <param name="ReusedIntegrations">Foreign IDs only: integrations whose generated nested types the declaring assembly already contains, so the requesting assembly refers to them instead of emitting its own.</param>
/// <param name="HasValidate">Whether the ID has a <c>Validate</c> method, so checked entry points can reject a value. For a foreign ID: whether it has a hook and the generated <c>TryCreate</c>, as it may have this one.</param>
/// <param name="UncheckedMarkers">Foreign IDs only: the number of <c>ValueTuple</c> parameters of the unchecked constructor, zero without a hook.</param>
/// <param name="HasDebuggerDisplayAttribute">Whether any part of the declaration already carries <c>[DebuggerDisplay]</c>, so the generated part does not repeat it.</param>
/// <param name="HasDebuggerStepThroughAttribute">Whether any part of the declaration already carries <c>[DebuggerStepThrough]</c>, so the generated part does not repeat it.</param>
/// <param name="HasDebuggerNonUserCodeAttribute">Whether any part of the declaration already carries <c>[DebuggerNonUserCode]</c>, so the generated part does not repeat it.</param>
internal sealed record IdDeclaration(
    string? Namespace,
    EquatableArray<ContainingType> ContainingTypes,
    string Name,
    Accessibility Accessibility,
    string Keyword,
    bool IsPartial,
    bool IsRefLike,
    int TypeParameterCount,
    string BackingType,
    bool BackingIsSupported,
    bool BackingIsUlid,
    SourceLocation BackingTypeLocation,
    EquatableArray<string> DeclaredMembers,
    bool HasJsonConverterAttribute,
    bool HasTypeConverterAttribute,
    SourceLocation Location,
    EquatableArray<SourceLocation> DuplicateAttributeLocations,
    EquatableArray<ExplicitIntegration> ExplicitIntegrations,
    bool HasMessagePackFormatterAttribute = false,
    bool HasOrleansSerializerAttribute = false,
    bool HasNewtonsoftJsonConverterAttribute = false,
    bool IsForeign = false,
    Integrations ReusedIntegrations = Integrations.None,
    bool HasGeneratedCodeAttribute = false,
    bool HasExcludeFromCodeCoverageAttribute = false,
    bool HasNormalizeInput = false,
    bool HasValidate = false,
    EquatableArray<IdInstance> Instances = default,
    int UncheckedMarkers = 0,
    bool HasDebuggerDisplayAttribute = false,
    bool HasDebuggerStepThroughAttribute = false,
    bool HasDebuggerNonUserCodeAttribute = false
)
{
    /// <summary>Whether a hook exists, so database reads use a private constructor.</summary>
    internal bool HasHook => HasNormalizeInput || HasValidate || UncheckedMarkers > 0;

    /// <summary>Whether the backing type is not supported, so no ID can be generated.</summary>
    internal bool HasUnsupportedBackingType => !BackingIsSupported;

    /// <summary>
    /// Copy that carries a placeholder for every source location, so two declarations that differ only in position
    /// compare equal. The count of duplicate attributes and explicit integrations is kept.
    /// </summary>
    internal IdDeclaration WithoutLocations() =>
        HasNoLocations
            ? this
            : this with
            {
                BackingTypeLocation = SourceLocation.None,
                Location = SourceLocation.None,
                DuplicateAttributeLocations = new EquatableArray<SourceLocation>(
                    DuplicateAttributeLocations
                        .AsImmutableArray()
                        .Select(static _ => SourceLocation.None)
                        .ToImmutableArray()
                ),
                ExplicitIntegrations = new EquatableArray<ExplicitIntegration>(
                    ExplicitIntegrations
                        .AsImmutableArray()
                        .Select(static i => i with { Location = SourceLocation.None })
                        .ToImmutableArray()
                ),
                Instances = new EquatableArray<IdInstance>(
                    Instances.AsImmutableArray().Select(static i => i.WithoutLocations()).ToImmutableArray()
                ),
            };

    // A valid ID without IdSupport attributes is created without locations; there is nothing to strip.
    private bool HasNoLocations =>
        ReferenceEquals(Location, SourceLocation.None)
        && ReferenceEquals(BackingTypeLocation, SourceLocation.None)
        && DuplicateAttributeLocations.AsImmutableArray().IsDefaultOrEmpty
        && ExplicitIntegrations.AsImmutableArray().IsDefaultOrEmpty
        && Instances.AsImmutableArray().All(static i => i.IsValid);
}
