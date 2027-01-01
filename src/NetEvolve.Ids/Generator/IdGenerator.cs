namespace NetEvolve.Ids.Generator;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetEvolve.CodeBuilder;
using NetEvolve.Ids.Builders;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Foreign;
using NetEvolve.Ids.Integration;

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

        // The emitters consume a location-free copy of this step per ID. The step also runs on its own, so the detection
        // result is available when the assembly declares no ID. It reports the assembly-level IdSupport requests once.
        context.RegisterSourceOutput(integrations, static (output, settings) =>
            DeclarationDiagnostics.ReportAssemblyIntegrations(output, settings)
        );

        // Everything else reads a copy without the positions of the assembly-level requests, so it stays unchanged when an
        // edit only moves them.
        var generationSettings = integrations.Select(static (settings, _) => settings.WithoutLocations());

        // Diagnostics need the source locations, but produce no source. They run again whenever an ID shifts.
        context.RegisterSourceOutput(declarations.Combine(generationSettings), static (output, pair) =>
        {
            var (declaration, settings) = pair;
            if (!DeclarationDiagnostics.Report(output, declaration))
            {
                // Only otherwise valid IDs get follow-up diagnostics about their instances and IdSupport attributes.
                DeclarationDiagnostics.ReportInstances(output, declaration);
                DeclarationDiagnostics.ReportIntegrations(output, declaration, settings);
            }
        });

        // Generation works on a location-free model, so it stays unchanged when an edit only moves the ID.
        var generationModels = declarations
            .Select(static (declaration, _) => declaration.WithoutLocations())
            .WithTrackingName(TrackingNames.GenerationModels);

        // Resolved and validated once per ID; every emitter reads this node instead of combining on its own.
        var resolvedModels = generationModels
            .Combine(generationSettings)
            .Select(
                static (pair, _) =>
                {
                    var (declaration, settings) = pair;
                    return new ResolvedDeclaration(
                        declaration,
                        settings.Resolve(declaration),
                        DeclarationRules.IsValid(declaration),
                        settings.MessagePackShape,
                        settings.GuidKind
                    );
                }
            )
            .WithTrackingName(TrackingNames.ResolvedModels);

        // One file per ID with all of its integrations: every syntax tree costs the compiler a fixed amount.
        context.RegisterSourceOutput(resolvedModels, static (output, resolved) =>
        {
            var (declaration, integrationsToGenerate, isValid, messagePackShape, guidKind) = resolved;
            if (isValid)
            {
                var sections = new List<(GeneratedSource.Using[] Usings, Action<CSharpCodeBuilder> Write)>();
                // Both libraries declare JsonConverter, so a file with both writes their types fully qualified.
                var qualifyJson =
                    integrationsToGenerate.HasFlag(Integrations.SystemTextJson)
                    && integrationsToGenerate.HasFlag(Integrations.NewtonsoftJson);
                // A nested type of the same name declared by the user wins; the convention extension then refers to it.
                if (
                    integrationsToGenerate.HasFlag(Integrations.EntityFramework)
                    && !declaration.DeclaredMembers.AsImmutableArray().Contains("N:EfCoreValueConverter")
                )
                {
                    sections.Add(EfCoreSourceBuilder.Build(declaration));
                }
                if (integrationsToGenerate.HasFlag(Integrations.SystemTextJson))
                {
                    sections.Add(SystemTextJsonSourceBuilder.Build(declaration, qualifyJson));
                }
                // A nested type of the same name declared by the user wins; the registration then refers to it.
                if (
                    integrationsToGenerate.HasFlag(Integrations.Dapper)
                    && !declaration.DeclaredMembers.AsImmutableArray().Contains("N:DapperTypeHandler")
                )
                {
                    sections.Add(DapperTypeHandlerSourceBuilder.Build(declaration));
                }
                if (integrationsToGenerate.HasFlag(Integrations.TypeConverter))
                {
                    sections.Add(TypeConverterSourceBuilder.Build(declaration));
                }
                // A formatter attribute the user applied wins: a second attribute would be CS0579, and a second formatter
                // for the same type is reported by the analyzer of MessagePack (MsgPack009).
                // A nested type of the same name declared by the user wins; the builder then only emits the attribute for it.
                if (
                    integrationsToGenerate.HasFlag(Integrations.MessagePack)
                    && !declaration.HasMessagePackFormatterAttribute
                )
                {
                    sections.Add(MessagePackFormatterSourceBuilder.Build(declaration, messagePackShape));
                }
                if (integrationsToGenerate.HasFlag(Integrations.NewtonsoftJson))
                {
                    sections.Add(NewtonsoftJsonSourceBuilder.Build(declaration, qualifyJson));
                }
                // The Orleans generator emits its own codec for a type with [GenerateSerializer]; a second codec would be ambiguous.
                if (integrationsToGenerate.HasFlag(Integrations.Orleans) && !declaration.HasOrleansSerializerAttribute)
                {
                    sections.Add(OrleansCodecSourceBuilder.Build(declaration));
                }

                output.AddSource(
                    GeneratedSource.GetHintName(declaration, "Id"),
                    IdSourceBuilder.Build(declaration, guidKind, sections)
                );
            }
        });

        // IDs of referenced assemblies, requested through [assembly: IdSupport...<T>]. The model is built from the referenced
        // symbol, so it takes part in the pipeline like a local ID.
        var foreignRequests = context
            .CompilationProvider.Select(
                static (compilation, cancellationToken) => ForeignIdFactory.Collect(compilation, cancellationToken)
            )
            .WithTrackingName(TrackingNames.ForeignRequests);

        context.RegisterSourceOutput(foreignRequests.Combine(generationSettings), static (output, pair) =>
            DeclarationDiagnostics.ReportForeign(output, pair.Left, pair.Right)
        );

        // The models are built from a copy without the positions, like the generation models of the local IDs.
        var foreignResolvedModels = foreignRequests
            .Select(static (requests, _) => ForeignIdFactory.WithoutLocations(requests))
            .Select(static (requests, _) => ForeignIdFactory.ToModels(requests))
            .WithTrackingName(TrackingNames.ForeignModels)
            .Combine(generationSettings)
            .SelectMany(static (pair, _) => ForeignIdFactory.Resolve(pair.Left, pair.Right))
            .WithTrackingName(TrackingNames.ForeignResolvedModels);

        // The types of a foreign ID are emitted into this assembly, unless the declaring assembly generated them already.
        context.RegisterSourceOutput(foreignResolvedModels, static (output, resolved) =>
        {
            var (declaration, requested, isValid, messagePackShape, _) = resolved;
            var emit = requested & ~declaration.ReusedIntegrations;
            if (!isValid)
            {
                return;
            }

            // One file per foreign ID, like a local ID. Newtonsoft.Json is not generated for a foreign ID, so the names of
            // System.Text.Json stay short.
            var sections = new List<(GeneratedSource.Using[] Usings, Action<CSharpCodeBuilder> Write)>();
            if (emit.HasFlag(Integrations.EntityFramework))
            {
                sections.Add(EfCoreSourceBuilder.Build(declaration));
            }
            // The same exceptions as for a local ID: the converter, formatter or serializer of the user wins.
            if (emit.HasFlag(Integrations.SystemTextJson) && !declaration.HasJsonConverterAttribute)
            {
                sections.Add(SystemTextJsonSourceBuilder.Build(declaration));
            }
            if (emit.HasFlag(Integrations.Dapper))
            {
                sections.Add(DapperTypeHandlerSourceBuilder.Build(declaration));
            }
            if (emit.HasFlag(Integrations.MessagePack) && !declaration.HasMessagePackFormatterAttribute)
            {
                sections.Add(MessagePackFormatterSourceBuilder.Build(declaration, messagePackShape));
            }
            if (emit.HasFlag(Integrations.Orleans) && !declaration.HasOrleansSerializerAttribute)
            {
                sections.Add(OrleansCodecSourceBuilder.Build(declaration));
            }

            if (sections.Count > 0)
            {
                output.AddSource(
                    GeneratedSource.GetHintName(declaration, "Foreign"),
                    GeneratedSource.Wrap(declaration, sections)
                );
            }
        });

        // The registration of an assembly covers its own IDs and the requested IDs of referenced assemblies.
        var allResolvedModels = resolvedModels
            .Collect()
            .Combine(foreignResolvedModels.Collect())
            .SelectMany(static (pair, _) => pair.Left.AddRange(pair.Right))
            .WithTrackingName(TrackingNames.AllResolvedModels);

        // One node for all shared files: the name is turned into an identifier once per change of the compilation.
        var assemblyName = context.CompilationProvider.Select(
            static (compilation, _) => EfCoreConventionSourceBuilder.ToIdentifier(compilation.AssemblyName)
        );

        EfCoreConventionSourceBuilder.Register(context, allResolvedModels, assemblyName);
        SystemTextJsonRegistrationSourceBuilder.Register(context, allResolvedModels, assemblyName);
        OpenApiSchemaSourceBuilder.Register(context, allResolvedModels, assemblyName);
        NSwagSchemaSourceBuilder.Register(context, allResolvedModels, assemblyName);
        SwashbuckleSchemaSourceBuilder.Register(context, allResolvedModels, assemblyName);
        DapperTypeHandlerSourceBuilder.Register(context, allResolvedModels, assemblyName);
        JsonSchemaSourceBuilder.Register(context, allResolvedModels, assemblyName, generationSettings);
        MessagePackFormatterSourceBuilder.Register(context, allResolvedModels, assemblyName);
        OrleansCodecSourceBuilder.Register(context, allResolvedModels);
        SerilogDestructuringSourceBuilder.Register(context, allResolvedModels, assemblyName);
    }
}
