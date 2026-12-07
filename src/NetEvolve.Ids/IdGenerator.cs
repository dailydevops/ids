namespace NetEvolve.Ids;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetEvolve.Ids.Builders;

/// <summary>
/// Entry point of the source generator for strongly typed IDs.
/// </summary>
[Generator(LanguageNames.CSharp)]
internal sealed class IdGenerator : IIncrementalGenerator
{
    private const string IdAttributeMetadataName = "NetEvolve.Ids.IdAttribute`1";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static output =>
            output.AddSource(MarkerAttributes.HintName, MarkerAttributes.Source)
        );

        var declarations = context
            .SyntaxProvider.ForAttributeWithMetadataName(
                IdAttributeMetadataName,
                static (node, _) => node is TypeDeclarationSyntax,
                static (attributeContext, cancellationToken) =>
                    IdDeclarationFactory.Create(attributeContext, cancellationToken)
            )
            .Where(static declaration => declaration is not null)
            .Select(static (declaration, _) => declaration!)
            .WithTrackingName(TrackingNames.Declarations);

        var integrations = context
            .CompilationProvider.Select(
                static (compilation, cancellationToken) => IntegrationDetector.Detect(compilation, cancellationToken)
            )
            .WithTrackingName(TrackingNames.Integrations);

        // The emitters consume this step per ID. The step also runs on its own, so the detection result is
        // available when the assembly declares no ID. It reports the assembly-level IdSupport requests once.
        context.RegisterSourceOutput(integrations, static (output, settings) =>
            DeclarationDiagnostics.ReportAssemblyIntegrations(output, settings)
        );

        // Diagnostics need the source locations, but produce no source. They run again whenever an ID shifts.
        context.RegisterSourceOutput(declarations.Combine(integrations), static (output, pair) =>
        {
            var (declaration, settings) = pair;
            if (!DeclarationDiagnostics.Report(output, declaration))
            {
                // Only otherwise valid IDs get follow-up diagnostics about their IdSupport attributes.
                DeclarationDiagnostics.ReportIntegrations(output, declaration, settings);
            }
        });

        // Generation works on a location-free model, so it stays unchanged when an edit only moves the ID.
        var generationModels = declarations
            .Select(static (declaration, _) => declaration.WithoutLocations())
            .WithTrackingName(TrackingNames.GenerationModels);

        // Resolved and validated once per ID; every emitter reads this node instead of combining on its own.
        var resolvedModels = generationModels
            .Combine(integrations)
            .Select(
                static (pair, _) =>
                {
                    var (declaration, settings) = pair;
                    return new ResolvedDeclaration(
                        declaration,
                        settings.Resolve(declaration),
                        EfCoreConventionSourceBuilder.IsValid(declaration)
                    );
                }
            )
            .WithTrackingName(TrackingNames.ResolvedModels);

        context.RegisterSourceOutput(resolvedModels, static (output, resolved) =>
        {
            var (declaration, integrationsToGenerate, isValid) = resolved;
            if (isValid)
            {
                output.AddSource(GeneratedSource.GetHintName(declaration, "Id"), IdSourceBuilder.Build(declaration));
                // A nested type of the same name declared by the user wins; the convention extension then refers to it.
                if (
                    integrationsToGenerate.HasFlag(Integrations.EntityFramework)
                    && !declaration.DeclaredMembers.AsImmutableArray().Contains("N:EfCoreValueConverter")
                )
                {
                    output.AddSource(
                        GeneratedSource.GetHintName(declaration, "EfCore"),
                        EfCoreSourceBuilder.Build(declaration)
                    );
                }
                if (integrationsToGenerate.HasFlag(Integrations.SystemTextJson))
                {
                    output.AddSource(
                        GeneratedSource.GetHintName(declaration, "SystemTextJson"),
                        SystemTextJsonSourceBuilder.Build(declaration)
                    );
                }
                // A nested type of the same name declared by the user wins; the registration then refers to it.
                if (
                    integrationsToGenerate.HasFlag(Integrations.Dapper)
                    && !declaration.DeclaredMembers.AsImmutableArray().Contains("N:DapperTypeHandler")
                )
                {
                    output.AddSource(
                        GeneratedSource.GetHintName(declaration, "Dapper"),
                        DapperTypeHandlerSourceBuilder.Build(declaration)
                    );
                }
                if (integrationsToGenerate.HasFlag(Integrations.TypeConverter))
                {
                    output.AddSource(
                        GeneratedSource.GetHintName(declaration, "TypeConverter"),
                        TypeConverterSourceBuilder.Build(declaration)
                    );
                }
                // A formatter attribute the user applied wins: a second attribute would be CS0579, and a second formatter
                // for the same type is reported by the analyzer of MessagePack (MsgPack009).
                // A nested type of the same name declared by the user wins; the builder then only emits the attribute for it.
                if (
                    integrationsToGenerate.HasFlag(Integrations.MessagePack)
                    && !declaration.HasMessagePackFormatterAttribute
                )
                {
                    output.AddSource(
                        GeneratedSource.GetHintName(declaration, "MessagePack"),
                        MessagePackFormatterSourceBuilder.Build(declaration)
                    );
                }
                if (integrationsToGenerate.HasFlag(Integrations.NewtonsoftJson))
                {
                    output.AddSource(
                        GeneratedSource.GetHintName(declaration, "NewtonsoftJson"),
                        NewtonsoftJsonSourceBuilder.Build(declaration)
                    );
                }
                // Nested types of the same name declared by the user win; the registration then refers to them.
                if (
                    integrationsToGenerate.HasFlag(Integrations.MongoDb)
                    && MongoDbSerializerSourceBuilder.Generates(declaration)
                )
                {
                    output.AddSource(
                        GeneratedSource.GetHintName(declaration, "MongoDb"),
                        MongoDbSerializerSourceBuilder.Build(declaration)
                    );
                }
                // The Orleans generator emits its own codec for a type with [GenerateSerializer]; a second codec would be ambiguous.
                if (integrationsToGenerate.HasFlag(Integrations.Orleans) && !declaration.HasOrleansSerializerAttribute)
                {
                    output.AddSource(
                        GeneratedSource.GetHintName(declaration, "Orleans"),
                        OrleansCodecSourceBuilder.Build(declaration)
                    );
                }
            }
        });

        EfCoreConventionSourceBuilder.Register(context, resolvedModels);
        SystemTextJsonRegistrationSourceBuilder.Register(context, resolvedModels);
        OpenApiSchemaSourceBuilder.Register(context, resolvedModels);
        NSwagSchemaSourceBuilder.Register(context, resolvedModels);
        SwashbuckleSchemaSourceBuilder.Register(context, resolvedModels);
        DapperTypeHandlerSourceBuilder.Register(context, resolvedModels);
        JsonSchemaSourceBuilder.Register(context, resolvedModels);
        MessagePackFormatterSourceBuilder.Register(context, resolvedModels);
        OrleansCodecSourceBuilder.Register(context, resolvedModels);
        MongoDbSerializerSourceBuilder.Register(context, resolvedModels);
    }
}
