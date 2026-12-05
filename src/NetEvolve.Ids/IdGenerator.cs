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
            .WithTrackingName(TrackingNames.Declarations);

        // The observable end of the pipeline; ID members are generated from the model in a later step.
        context.RegisterSourceOutput(declarations, static (_, _) => { });
    }
}
