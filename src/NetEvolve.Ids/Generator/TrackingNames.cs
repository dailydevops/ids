namespace NetEvolve.Ids.Generator;

using NetEvolve.Ids.Integration;

/// <summary>Names of the tracked pipeline steps, used by tests to observe caching.</summary>
internal static class TrackingNames
{
    internal const string Declarations = nameof(Declarations);

    internal const string Integrations = nameof(Integrations);

    internal const string GenerationModels = nameof(GenerationModels);

    internal const string ForeignRequests = nameof(ForeignRequests);

    internal const string ForeignModels = nameof(ForeignModels);

    internal const string ForeignResolvedModels = nameof(ForeignResolvedModels);

    internal const string ResolvedModels = nameof(ResolvedModels);

    internal const string AllResolvedModels = nameof(AllResolvedModels);

    internal const string Conventions = nameof(Conventions);

    internal const string JsonConverters = nameof(JsonConverters);

    internal const string OpenApiSchemas = nameof(OpenApiSchemas);
    internal const string NSwagSchemas = nameof(NSwagSchemas);
    internal const string SwashbuckleSchemas = nameof(SwashbuckleSchemas);

    internal const string DapperTypeHandlers = nameof(DapperTypeHandlers);

    internal const string JsonSchemas = nameof(JsonSchemas);

    internal const string MessagePackFormatters = nameof(MessagePackFormatters);

    internal const string OrleansTypeManifest = nameof(OrleansTypeManifest);

    internal const string SerilogDestructuring = nameof(SerilogDestructuring);
}
