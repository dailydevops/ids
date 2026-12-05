namespace NetEvolve.Ids;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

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

        // The emitters for the individual integrations consume this step as they are added; registering it keeps the
        // step part of the pipeline in the meantime.
        context.RegisterSourceOutput(integrations, static (_, _) => { });

        context.RegisterSourceOutput(declarations, static (output, declaration) =>
        {
            // Diagnostics for invalid declarations are reported by a later step; until then they are skipped.
            if (IdSourceBuilder.IsValid(declaration))
            {
                output.AddSource(IdSourceBuilder.GetHintName(declaration), IdSourceBuilder.Build(declaration));
            }
        });
    }
}
