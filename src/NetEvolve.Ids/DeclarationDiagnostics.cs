namespace NetEvolve.Ids;

using Microsoft.CodeAnalysis;

/// <summary>
/// Diagnostics for invalid <c>[Id&lt;T&gt;]</c> declarations. The IDs form one continuous sequence, tracked in
/// <c>AnalyzerReleases.Unshipped.md</c>.
/// </summary>
internal static class DeclarationDiagnostics
{
    private const string Category = "Usage";

    internal static readonly DiagnosticDescriptor NotPartial = Create(
        "NEID0001",
        "ID type must be partial",
        "The type '{0}' must be declared partial to receive generated members"
    );

    internal static readonly DiagnosticDescriptor NotPlainStruct = Create(
        "NEID0002",
        "ID type must be a plain struct",
        "The type '{0}' is declared as '{1}', but an ID must be a plain struct"
    );

    internal static readonly DiagnosticDescriptor GenericType = Create(
        "NEID0003",
        "ID type must not be generic",
        "The type '{0}' must not be generic, nor be nested in a generic type"
    );

    internal static readonly DiagnosticDescriptor ContainingTypeNotPartial = Create(
        "NEID0004",
        "Containing type of an ID must be partial",
        "The type '{0}' is nested in '{1}', which must be declared partial"
    );

    internal static readonly DiagnosticDescriptor DuplicateAttribute = Create(
        "NEID0005",
        "ID attribute must be applied once",
        "The type '{0}' has more than one Id attribute, only one is allowed"
    );

    internal static readonly DiagnosticDescriptor NotPublicOrInternal = Create(
        "NEID0007",
        "ID type must be public or internal",
        "The type '{0}' has an effective accessibility of '{1}', but an ID must be public or internal"
    );

    internal static readonly DiagnosticDescriptor UnsupportedBackingType = Create(
        "NEID0010",
        "Backing type is not supported",
        "The backing type '{0}' of '{1}' is not supported: {2}"
    );

    internal static readonly DiagnosticDescriptor RedundantIntegrationAttribute = new(
        "NEID0008",
        "Integration attribute is redundant",
        "The {0} requests the {1} integration explicitly, but it is generated automatically or requested already",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink("NEID0008")
    );

    internal static readonly DiagnosticDescriptor IntegrationLibraryMissing = Create(
        "NEID0009",
        "Integration library is not referenced",
        "The {0} requests the {1} integration, but its library is not referenced"
    );

    /// <summary>Reports the diagnostics of the explicit integration requests of the declaration.</summary>
    internal static void ReportIntegrations(
        SourceProductionContext context,
        IdDeclaration declaration,
        IntegrationSettings settings
    )
    {
        foreach (var request in declaration.ExplicitIntegrations.AsImmutableArray())
        {
            ReportRequest(
                context,
                request,
                $"type '{declaration.Name}'",
                settings,
                settings.AutoGeneration || settings.IsRequestedByAssembly(request.Integration)
            );
        }
    }

    /// <summary>Reports the diagnostics of the assembly-level integration requests, once per compilation.</summary>
    internal static void ReportAssemblyIntegrations(SourceProductionContext context, IntegrationSettings settings)
    {
        foreach (var request in settings.AssemblyRequests.AsImmutableArray())
        {
            ReportRequest(context, request, "assembly", settings, settings.AutoGeneration);
        }
    }

    private static void ReportRequest(
        SourceProductionContext context,
        ExplicitIntegration request,
        string name,
        IntegrationSettings settings,
        bool redundant
    )
    {
        var descriptor =
            !settings.Detected.HasFlag(request.Integration) ? IntegrationLibraryMissing
            : redundant ? RedundantIntegrationAttribute
            : null;
        if (descriptor is not null)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, ToLocation(request.Location), name, request.Integration)
            );
        }
    }

    /// <summary>Reports every diagnostic of the declaration.</summary>
    /// <returns><see langword="true"/> when at least one diagnostic was reported, so no source must be generated.</returns>
    internal static bool Report(SourceProductionContext context, IdDeclaration declaration)
    {
        var reported = false;
        var location = ToLocation(declaration.Location);

        void Report(DiagnosticDescriptor descriptor, Location where, params object[] args)
        {
            context.ReportDiagnostic(Diagnostic.Create(descriptor, where, args));
            reported = true;
        }

        if (declaration.Keyword != "struct" || declaration.IsRefLike)
        {
            Report(
                NotPlainStruct,
                location,
                declaration.Name,
                declaration.IsRefLike ? "ref " + declaration.Keyword : declaration.Keyword
            );
        }
        else if (!declaration.IsPartial)
        {
            Report(NotPartial, location, declaration.Name);
        }

        var containingTypes = declaration.ContainingTypes.AsImmutableArray();
        if (declaration.TypeParameterCount > 0 || containingTypes.Any(static t => t.TypeParameterCount > 0))
        {
            Report(GenericType, location, declaration.Name);
        }

        foreach (var containingType in containingTypes.Where(static t => !t.IsPartial))
        {
            Report(ContainingTypeNotPartial, location, declaration.Name, containingType.Name);
        }

        var narrowest = GetEffectiveAccessibility(declaration);
        if (narrowest is not (Accessibility.Public or Accessibility.Internal))
        {
            Report(NotPublicOrInternal, location, declaration.Name, Describe(narrowest));
        }

        if (declaration.HasUnsupportedBackingType)
        {
            // A reference type cannot be fixed by implementing interfaces, so only the value type rule is named.
            var reason = declaration.BackingIsReferenceType
                ? "only value types can back an ID"
                : "it must implement " + string.Join(", ", declaration.MissingBackingInterfaces.AsImmutableArray());
            Report(
                UnsupportedBackingType,
                ToLocation(declaration.BackingTypeLocation),
                declaration.BackingType.Replace("global::", string.Empty),
                declaration.Name,
                reason
            );
        }

        foreach (var duplicate in declaration.DuplicateAttributeLocations.AsImmutableArray())
        {
            Report(DuplicateAttribute, ToLocation(duplicate), declaration.Name);
        }

        return reported;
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

    private static Location ToLocation(SourceLocation location) =>
        Location.Create(location.FilePath, location.Span, location.LineSpan);

    private static DiagnosticDescriptor Create(string id, string title, string messageFormat) =>
        new(
            id,
            title,
            messageFormat,
            Category,
            DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            helpLinkUri: HelpLink(id)
        );

    /// <summary>Gets the URL of the documentation page of the diagnostic with the given ID.</summary>
    internal static string HelpLink(string id) =>
        $"https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid{id.Substring(4)}.md";
}
